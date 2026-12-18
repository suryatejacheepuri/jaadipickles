using System.Text.Json;
using FluentValidation;
using FoodCommerce.Application.Checkout;
using FoodCommerce.Application.Common;
using FoodCommerce.Application.Payments;
using FoodCommerce.Infrastructure.Checkout;
using FoodCommerce.Domain.Ordering;
using FoodCommerce.Domain.Payments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FoodCommerce.Infrastructure.Payments;

internal sealed class PaymentService(
    IApplicationDbContext db,
    IOptions<RazorpayOptions> razorpayOptions,
    IRazorpayClient razorpay,
    IValidator<VerifyPaymentRequest> verifyValidator,
    IValidator<RefundRequest> refundValidator,
    PaymentCaptureProcessor captureProcessor) : IPaymentService
{
    private readonly RazorpayOptions _options = razorpayOptions.Value;

    public async Task<Result<PaymentStatusDto>> VerifyCheckoutAsync(Guid userId, VerifyPaymentRequest request, CancellationToken cancellationToken)
    {
        if (await ValidateVerifyAsync(request, cancellationToken) is { } err)
        {
            return err;
        }

        if (!RazorpaySignatures.VerifyCheckout(request.RazorpayOrderId, request.RazorpayPaymentId, request.RazorpaySignature, _options.KeySecret))
        {
            return new Error("payment.invalid_signature", "Payment verification failed.", ErrorType.Validation);
        }

        return await captureProcessor.CaptureAsync(
            userId,
            request.OrderId,
            request.RazorpayOrderId,
            request.RazorpayPaymentId,
            "checkout",
            $"checkout:{request.RazorpayPaymentId}",
            "payment.captured",
            null,
            signatureVerified: true,
            cancellationToken);
    }

    public async Task ProcessWebhookAsync(string rawBody, string? signature, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(signature)
            || !RazorpaySignatures.VerifyWebhook(rawBody, signature, _options.WebhookSecret))
        {
            throw new UnauthorizedAccessException("Invalid Razorpay webhook signature.");
        }

        using var doc = JsonDocument.Parse(rawBody);
        var root = doc.RootElement;
        var eventId = root.GetProperty("id").GetString();
        var eventName = root.GetProperty("event").GetString();
        var payload = root.GetProperty("payload");
        var paymentEntity = payload.GetProperty("payment").GetProperty("entity");
        var orderEntity = payload.GetProperty("order").GetProperty("entity");
        var providerPaymentId = paymentEntity.GetProperty("id").GetString();
        var providerOrderId = orderEntity.GetProperty("id").GetString();
        var status = paymentEntity.TryGetProperty("status", out var st) ? st.GetString() : null;
        var notes = orderEntity.TryGetProperty("notes", out var n) && n.TryGetProperty("orderId", out var oid)
            ? oid.GetString()
            : null;
        if (!Guid.TryParse(notes, out var orderId))
        {
            orderId = await db.Payments.AsNoTracking()
                .Where(p => p.ProviderOrderId == providerOrderId)
                .Select(p => p.OrderId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        if (orderId == Guid.Empty)
        {
            return;
        }

        var userId = await db.Orders.AsNoTracking().Where(o => o.Id == orderId).Select(o => o.UserId).FirstAsync(cancellationToken);

        if (string.Equals(status, "captured", StringComparison.OrdinalIgnoreCase)
            || string.Equals(eventName, "payment.captured", StringComparison.OrdinalIgnoreCase))
        {
            await captureProcessor.CaptureAsync(
                userId,
                orderId,
                providerOrderId!,
                providerPaymentId!,
                "webhook",
                eventId,
                eventName,
                rawBody,
                signatureVerified: true,
                cancellationToken);
            return;
        }

        if (string.Equals(status, "failed", StringComparison.OrdinalIgnoreCase)
            || string.Equals(eventName, "payment.failed", StringComparison.OrdinalIgnoreCase))
        {
            var code = paymentEntity.TryGetProperty("error_code", out var ec) ? ec.GetString() : null;
            var reason = paymentEntity.TryGetProperty("error_description", out var er) ? er.GetString() : null;
            await captureProcessor.MarkFailedAsync(providerOrderId!, providerPaymentId, eventId, eventName, rawBody, true, code, reason, cancellationToken);
        }
    }

    public async Task<Result<PaymentStatusDto>> CompleteSimulatedPaymentAsync(Guid userId, Guid orderId, CancellationToken cancellationToken)
    {
        if (!_options.IsSimulated)
        {
            return new Error("payment.simulation_unavailable", "Simulated checkout is not enabled.", ErrorType.Forbidden);
        }

        var payment = await db.Payments.Where(p => p.OrderId == orderId).OrderByDescending(p => p.AttemptNumber).FirstOrDefaultAsync(cancellationToken);
        if (payment?.ProviderOrderId is null)
        {
            return new Error(CheckoutErrorCodes.PaymentNotFound, "Payment attempt not found.", ErrorType.NotFound);
        }

        var providerPaymentId = razorpay.CreateSimulatedPaymentId(payment.ProviderOrderId);
        return await captureProcessor.CaptureAsync(
            userId,
            orderId,
            payment.ProviderOrderId,
            providerPaymentId,
            "simulated",
            $"simulated:{providerPaymentId}",
            "payment.captured",
            null,
            signatureVerified: true,
            cancellationToken);
    }

    public async Task<Result<RefundDto>> RefundAsync(Guid orderId, RefundRequest request, Guid? requestedByUserId, CancellationToken cancellationToken)
    {
        if (await ValidateRefundAsync(request, cancellationToken) is { } err)
        {
            return err;
        }

        var existing = await db.Refunds.AsNoTracking().FirstOrDefaultAsync(r => r.IdempotencyKey == request.IdempotencyKey, cancellationToken);
        if (existing is not null)
        {
            return new RefundDto(existing.Id, existing.Amount, existing.Status.ToString(), existing.ProviderRefundId);
        }

        var order = await db.Orders.SingleOrDefaultAsync(o => o.Id == orderId, cancellationToken);
        if (order is null)
        {
            return new Error(CheckoutErrorCodes.OrderNotFound, "Order not found.", ErrorType.NotFound);
        }

        if (order.PaymentStatus is not PaymentStatus.Paid and not PaymentStatus.PartiallyRefunded)
        {
            return new Error("payment.refund_not_allowed", "Only paid orders can be refunded.", ErrorType.Validation);
        }

        var payment = await db.Payments.Where(p => p.OrderId == orderId && p.Status == PaymentAttemptStatus.Captured)
            .OrderByDescending(p => p.AttemptNumber)
            .FirstOrDefaultAsync(cancellationToken);
        if (payment?.ProviderPaymentId is null)
        {
            return new Error(CheckoutErrorCodes.PaymentNotFound, "Captured payment not found.", ErrorType.NotFound);
        }

        if (request.Amount > order.GrandTotal)
        {
            return new Error("payment.refund_amount", "Refund exceeds order total.", ErrorType.Validation);
        }

        var refundResponse = await razorpay.CreateRefundAsync(
            new RazorpayRefundRequest(payment.ProviderPaymentId, FoodCommerce.Infrastructure.Checkout.CheckoutService.ToPaise(request.Amount), request.Reason),
            cancellationToken);

        var refund = new Refund
        {
            Id = Guid.NewGuid(),
            PaymentId = payment.Id,
            OrderId = orderId,
            ProviderRefundId = refundResponse.Id,
            Amount = request.Amount,
            Currency = order.Currency,
            Status = RefundStatus.Processed,
            Reason = request.Reason,
            RequestedByUserId = requestedByUserId,
            IdempotencyKey = request.IdempotencyKey,
            ProcessedAtUtc = TimeProvider.System.GetUtcNow(),
        };

        payment.Status = request.Amount >= order.GrandTotal ? PaymentAttemptStatus.Refunded : PaymentAttemptStatus.PartiallyRefunded;
        order.PaymentStatus = request.Amount >= order.GrandTotal ? PaymentStatus.Refunded : PaymentStatus.PartiallyRefunded;

        db.Refunds.Add(refund);
        await db.SaveChangesAsync(cancellationToken);
        return new RefundDto(refund.Id, refund.Amount, refund.Status.ToString(), refund.ProviderRefundId);
    }

    private async Task<Error?> ValidateVerifyAsync(VerifyPaymentRequest request, CancellationToken cancellationToken)
    {
        var result = await verifyValidator.ValidateAsync(request, cancellationToken);
        if (result.IsValid)
        {
            return null;
        }

        var errors = result.Errors.GroupBy(e => e.PropertyName).ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
        return Error.Validation(errors);
    }

    private async Task<Error?> ValidateRefundAsync(RefundRequest request, CancellationToken cancellationToken)
    {
        var result = await refundValidator.ValidateAsync(request, cancellationToken);
        if (result.IsValid)
        {
            return null;
        }

        var errors = result.Errors.GroupBy(e => e.PropertyName).ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
        return Error.Validation(errors);
    }
}