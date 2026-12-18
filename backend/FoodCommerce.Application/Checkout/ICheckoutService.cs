using FoodCommerce.Application.Common;

namespace FoodCommerce.Application.Checkout;

public interface ICheckoutService
{
    Task<Result<CheckoutPreviewDto>> GetPreviewAsync(Guid userId, CancellationToken cancellationToken);

    Task<Result<CheckoutSessionDto>> PlaceOrderAsync(Guid userId, PlaceOrderRequest request, CancellationToken cancellationToken);

    Task<Result<CheckoutSessionDto>> RetryPaymentAsync(Guid userId, Guid orderId, CancellationToken cancellationToken);

    Task<Result<PaymentStatusDto>> GetPaymentStatusAsync(Guid userId, Guid orderId, CancellationToken cancellationToken);
}