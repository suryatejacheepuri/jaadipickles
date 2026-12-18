namespace FoodCommerce.Application.Payments;

public sealed record RazorpayOrderRequest(
    int AmountPaise,
    string Currency,
    string Receipt,
    string? NotesOrderId);

public sealed record RazorpayOrderResponse(string Id, int Amount, string Currency, string Status);

public sealed record RazorpayRefundRequest(string PaymentId, int AmountPaise, string? Notes);

public sealed record RazorpayRefundResponse(string Id, string Status);

public interface IRazorpayClient
{
    string KeyId { get; }

    string CheckoutMode { get; }

    Task<RazorpayOrderResponse> CreateOrderAsync(RazorpayOrderRequest request, CancellationToken cancellationToken);

    Task<RazorpayRefundResponse> CreateRefundAsync(RazorpayRefundRequest request, CancellationToken cancellationToken);

    /// <summary>Issues a synthetic payment id for simulated checkout (never used with the live API).</summary>
    string CreateSimulatedPaymentId(string razorpayOrderId);
}