using FoodCommerce.Application.Common;

namespace FoodCommerce.Application.Checkout;

public interface IPaymentService
{
    Task<Result<PaymentStatusDto>> VerifyCheckoutAsync(Guid userId, VerifyPaymentRequest request, CancellationToken cancellationToken);

    Task ProcessWebhookAsync(string rawBody, string? signature, CancellationToken cancellationToken);

    /// <summary>Runs the same capture pipeline as verify/webhook. Only available in simulated checkout mode for automated tests.</summary>
    Task<Result<PaymentStatusDto>> CompleteSimulatedPaymentAsync(Guid userId, Guid orderId, CancellationToken cancellationToken);

    Task<Result<RefundDto>> RefundAsync(Guid orderId, RefundRequest request, Guid? requestedByUserId, CancellationToken cancellationToken);
}