using FoodCommerce.Application.Checkout;

namespace FoodCommerce.Application.Orders;

public static class OrderErrorCodes
{
    public const string NotFound = "orders.not_found";
    public const string CancelNotAllowed = "orders.cancel_not_allowed";
    public const string StatusTransition = "orders.invalid_status_transition";
    public const string ConcurrencyConflict = "orders.concurrency_conflict";
}

public sealed record OrderListItemDto(
    Guid OrderId,
    string OrderNumber,
    string Status,
    string PaymentStatus,
    decimal GrandTotal,
    string Currency,
    int ItemCount,
    DateTimeOffset PlacedAtUtc,
    DateOnly? EstimatedDeliveryDate);

public sealed record OrderListPageDto(
    IReadOnlyList<OrderListItemDto> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record AdminOrderListItemDto(
    Guid OrderId,
    string OrderNumber,
    string CustomerName,
    string CustomerEmail,
    string CustomerMobile,
    string Channel,
    decimal? OfflineCashAmount,
    decimal? OfflineUpiAmount,
    string? ServedByName,
    string Status,
    string PaymentStatus,
    decimal GrandTotal,
    string Currency,
    int ItemCount,
    DateTimeOffset PlacedAtUtc);

public sealed record AdminOrderListPageDto(
    IReadOnlyList<AdminOrderListItemDto> Items,
    int Page,
    int PageSize,
    int TotalCount);

public sealed record OrderRefundDto(
    Guid Id,
    decimal Amount,
    string Status,
    string Reason,
    DateTimeOffset? ProcessedAtUtc);

public sealed record OrderStatusEventDto(
    string? FromStatus,
    string ToStatus,
    string? Note,
    DateTimeOffset ChangedAtUtc);

public sealed record OrderDetailDto(
    CheckoutOrderSummaryDto Summary,
    string? CustomerNote,
    DateTimeOffset? PaidAtUtc,
    IReadOnlyList<OrderRefundDto> Refunds,
    IReadOnlyList<OrderStatusEventDto> Timeline,
    bool CanCancel);

public sealed record AdminOrderDetailDto(
    OrderDetailDto Order,
    string CustomerName,
    string CustomerEmail,
    string CustomerMobile,
    byte[] RowVersion);

public sealed record CancelOrderRequest(string Reason);

public sealed record UpdateOrderFulfilmentRequest(
    string Status,
    string? Note,
    string? Carrier,
    string? TrackingNumber,
    string? TrackingUrl,
    DateOnly? EstimatedDeliveryDate,
    byte[] RowVersion);

public sealed record OrderListQuery(
    string? Search = null,
    string? Status = null,
    string? PaymentStatus = null,
    int Page = 1,
    int PageSize = 20);