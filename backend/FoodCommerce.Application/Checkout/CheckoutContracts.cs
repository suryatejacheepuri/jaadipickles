using FoodCommerce.Application.ShoppingCart;

namespace FoodCommerce.Application.Checkout;

public static class CheckoutErrorCodes
{
    public const string CartEmpty = "checkout.cart_empty";
    public const string CartBlocked = "checkout.cart_blocked";
    public const string AddressNotFound = "checkout.address_not_found";
    public const string OrderNotFound = "checkout.order_not_found";
    public const string OrderNotPayable = "checkout.order_not_payable";
    public const string ConcurrencyConflict = "checkout.concurrency_conflict";
    public const string PaymentNotFound = "checkout.payment_not_found";
}

public sealed record AddressDto(
    Guid Id,
    string Label,
    string FullName,
    string MobileNumber,
    string Line1,
    string? Line2,
    string? Landmark,
    string City,
    string State,
    string PostalCode,
    string CountryCode,
    bool IsDefault);

public sealed record UpsertAddressRequest(
    string Label,
    string FullName,
    string MobileNumber,
    string Line1,
    string? Line2,
    string? Landmark,
    string City,
    string State,
    string PostalCode,
    string CountryCode,
    bool IsDefault);

public sealed record CheckoutPreviewDto(
    CartDto Cart,
    IReadOnlyList<AddressDto> SavedAddresses,
    string CustomerName,
    string CustomerEmail,
    string CustomerMobile);

public sealed record CheckoutAddressSelection(
    Guid? AddressId,
    UpsertAddressRequest? NewAddress,
    bool SaveNewAddress);

public sealed record PlaceOrderRequest(
    CheckoutAddressSelection Address,
    string IdempotencyKey,
    string? CustomerNote,
    byte[] CartRowVersion);

public sealed record CheckoutOrderSummaryDto(
    Guid OrderId,
    string OrderNumber,
    string Status,
    string PaymentStatus,
    CartTotalsDto Totals,
    IReadOnlyList<CheckoutOrderLineDto> Lines,
    ShippingAddressDto ShippingAddress,
    DateTimeOffset PlacedAtUtc,
    DateOnly? EstimatedDeliveryDate = null,
    string? Carrier = null,
    string? TrackingNumber = null,
    string? TrackingUrl = null,
    DateTimeOffset? DeliveredAtUtc = null,
    DateTimeOffset? CancelledAtUtc = null,
    string? CancellationReason = null);

public sealed record CheckoutOrderLineDto(
    string ProductName,
    string VariantName,
    string Sku,
    string? ImageUrl,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

public sealed record ShippingAddressDto(
    string FullName,
    string MobileNumber,
    string Line1,
    string? Line2,
    string? Landmark,
    string City,
    string State,
    string PostalCode,
    string CountryCode);

public sealed record CheckoutSessionDto(
    Guid OrderId,
    string OrderNumber,
    Guid PaymentId,
    int AttemptNumber,
    string CheckoutMode,
    string RazorpayKeyId,
    string RazorpayOrderId,
    int AmountPaise,
    string Currency,
    string CustomerName,
    string CustomerEmail,
    string CustomerMobile,
    CheckoutOrderSummaryDto Order);

public sealed record VerifyPaymentRequest(
    Guid OrderId,
    string RazorpayPaymentId,
    string RazorpayOrderId,
    string RazorpaySignature);

public sealed record PaymentStatusDto(
    Guid OrderId,
    string OrderNumber,
    string OrderStatus,
    string PaymentStatus,
    string? PaymentAttemptStatus,
    bool Paid,
    bool CanRetry,
    CheckoutOrderSummaryDto? Order);

public sealed record RefundRequest(decimal Amount, string Reason, string IdempotencyKey);

public sealed record RefundDto(Guid Id, decimal Amount, string Status, string? ProviderRefundId);