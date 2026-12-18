using System.Text.Json;
using FoodCommerce.Application.Checkout;
using InfraCheckoutService = FoodCommerce.Infrastructure.Checkout.CheckoutService;
using FoodCommerce.Application.Common;
using FoodCommerce.Application.Payments;
using FoodCommerce.Domain.Catalog;
using FoodCommerce.Domain.Ordering;
using FoodCommerce.Domain.Payments;
using Microsoft.EntityFrameworkCore;

namespace FoodCommerce.Infrastructure.Payments;

internal sealed class PaymentCaptureProcessor(
    IApplicationDbContext db,
    TimeProvider timeProvider)
{
    public async Task<Result<PaymentStatusDto>> CaptureAsync(
        Guid userId,
        Guid orderId,
        string providerOrderId,
        string providerPaymentId,
        string source,
        string? eventId,
        string? eventName,
        string? rawPayload,
        bool signatureVerified,
        CancellationToken cancellationToken)
    {
        var order = await db.Orders.Include(o => o.Items).SingleOrDefaultAsync(o => o.Id == orderId && o.UserId == userId, cancellationToken);
        if (order is null)
        {
            return new Error(CheckoutErrorCodes.OrderNotFound, "Order not found.", ErrorType.NotFound);
        }

        if (order.PaymentStatus == PaymentStatus.Paid)
        {
            var existingPayment = await db.Payments.AsNoTracking().Where(p => p.OrderId == orderId).OrderByDescending(p => p.AttemptNumber).FirstAsync(cancellationToken);
            return InfraCheckoutService.MapStatus(order, existingPayment);
        }

        if (!string.IsNullOrEmpty(eventId))
        {
            var duplicate = await db.PaymentTransactions.AnyAsync(t => t.ProviderEventId == eventId, cancellationToken);
            if (duplicate)
            {
                var payment = await db.Payments.AsNoTracking().Where(p => p.OrderId == orderId).OrderByDescending(p => p.AttemptNumber).FirstAsync(cancellationToken);
                return InfraCheckoutService.MapStatus(order, payment);
            }
        }

        var attempt = await db.Payments
            .Include(p => p.Transactions)
            .SingleOrDefaultAsync(p => p.OrderId == orderId && p.ProviderOrderId == providerOrderId, cancellationToken);
        if (attempt is null)
        {
            return new Error(CheckoutErrorCodes.PaymentNotFound, "Payment attempt not found for this order.", ErrorType.NotFound);
        }

        if (attempt.Status == PaymentAttemptStatus.Captured)
        {
            return InfraCheckoutService.MapStatus(order, attempt);
        }

        var now = timeProvider.GetUtcNow();
        attempt.Transactions.Add(new PaymentTransaction
        {
            Id = Guid.NewGuid(),
            PaymentId = attempt.Id,
            Type = source switch
            {
                "webhook" => PaymentTransactionType.Webhook,
                "checkout" => PaymentTransactionType.CheckoutCallback,
                _ => PaymentTransactionType.Capture,
            },
            ProviderEventId = eventId,
            EventName = eventName,
            ProviderPaymentId = providerPaymentId,
            Amount = order.GrandTotal,
            Status = "captured",
            SignatureVerified = signatureVerified,
            RawPayload = rawPayload,
            ReceivedAtUtc = now,
            ProcessedAtUtc = now,
        });

        PaymentStateMachine.MarkCaptured(attempt, providerPaymentId, "card", now);
        OrderStateMachine.MarkPaid(order, now);

        foreach (var item in order.Items)
        {
            var inventory = await db.Inventory.SingleOrDefaultAsync(i => i.VariantId == item.VariantId, cancellationToken);
            if (inventory is not null)
            {
                OrderStateMachine.CommitInventoryOnCapture(inventory, item.Quantity);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return InfraCheckoutService.MapStatus(order, attempt);
    }

    public async Task MarkFailedAsync(
        string providerOrderId,
        string? providerPaymentId,
        string? eventId,
        string? eventName,
        string? rawPayload,
        bool signatureVerified,
        string? code,
        string? reason,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(eventId))
        {
            var duplicate = await db.PaymentTransactions.AnyAsync(t => t.ProviderEventId == eventId, cancellationToken);
            if (duplicate)
            {
                return;
            }
        }

        var attempt = await db.Payments
            .Include(p => p.Order)
            .ThenInclude(o => o.Items)
            .SingleOrDefaultAsync(p => p.ProviderOrderId == providerOrderId, cancellationToken);
        if (attempt is null || attempt.Status == PaymentAttemptStatus.Captured)
        {
            return;
        }

        var now = timeProvider.GetUtcNow();
        PaymentStateMachine.MarkFailed(attempt, code, reason);
        OrderStateMachine.MarkPaymentFailed(attempt.Order, now, reason);

        foreach (var item in attempt.Order.Items)
        {
            var inventory = await db.Inventory.SingleOrDefaultAsync(i => i.VariantId == item.VariantId, cancellationToken);
            if (inventory is not null)
            {
                OrderStateMachine.ReleaseInventoryOnFailure(attempt.Order, inventory, item.Quantity);
            }
        }

        attempt.Transactions.Add(new PaymentTransaction
        {
            Id = Guid.NewGuid(),
            PaymentId = attempt.Id,
            Type = PaymentTransactionType.Webhook,
            ProviderEventId = eventId,
            EventName = eventName,
            ProviderPaymentId = providerPaymentId,
            Amount = attempt.Amount,
            Status = "failed",
            SignatureVerified = signatureVerified,
            RawPayload = rawPayload,
            ReceivedAtUtc = now,
            ProcessedAtUtc = now,
            ProcessingError = reason,
        });

        await db.SaveChangesAsync(cancellationToken);
    }
}