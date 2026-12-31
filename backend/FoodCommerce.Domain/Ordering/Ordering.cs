using FoodCommerce.Domain.Catalog;
using FoodCommerce.Domain.Commerce;
using FoodCommerce.Domain.Common;
using FoodCommerce.Domain.Identity;

namespace FoodCommerce.Domain.Ordering;

/// <summary>Order lifecycle. Transitions are enforced by the order state machine (Phase 5/6).</summary>
public enum OrderStatus
{
    PendingPayment = 1,
    Confirmed = 2,
    Processing = 3,
    Packed = 4,
    Shipped = 5,
    OutForDelivery = 6,
    Delivered = 7,
    Cancelled = 8,
    PaymentFailed = 9,
    Returned = 10,
}

public enum PaymentStatus
{
    Pending = 1,
    Authorized = 2,
    Paid = 3,
    Failed = 4,
    PartiallyRefunded = 5,
    Refunded = 6,
}

public enum SalesChannel
{
    Online = 1,
    OfflineCounter = 2,
}

/// <summary>Immutable delivery address snapshot taken at checkout.</summary>
public sealed class ShippingAddressSnapshot
{
    public string FullName { get; set; } = string.Empty;

    public string MobileNumber { get; set; } = string.Empty;

    public string Line1 { get; set; } = string.Empty;

    public string? Line2 { get; set; }

    public string? Landmark { get; set; }

    public string City { get; set; } = string.Empty;

    public string State { get; set; } = string.Empty;

    public string PostalCode { get; set; } = string.Empty;

    public string CountryCode { get; set; } = "IN";
}

public sealed class Order : AuditableEntity, IConcurrencyAware
{
    public string OrderNumber { get; set; } = string.Empty;

    public Guid UserId { get; set; }

    public User User { get; set; } = null!;

    public OrderStatus Status { get; set; } = OrderStatus.PendingPayment;

    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Pending;

    public SalesChannel Channel { get; set; } = SalesChannel.Online;

    /// <summary>Staff member who recorded an offline counter sale.</summary>
    public Guid? ServedByUserId { get; set; }

    public User? ServedByUser { get; set; }

    /// <summary>Cash portion for offline counter sales (audit).</summary>
    public decimal? OfflineCashAmount { get; set; }

    /// <summary>UPI / online portion for offline counter sales (audit).</summary>
    public decimal? OfflineUpiAmount { get; set; }

    public string Currency { get; set; } = "INR";

    public decimal Subtotal { get; set; }

    public decimal DiscountTotal { get; set; }

    public decimal TaxTotal { get; set; }

    public decimal ShippingTotal { get; set; }

    public decimal GrandTotal { get; set; }

    public Guid? CouponId { get; set; }

    public Coupon? Coupon { get; set; }

    public string? CouponCode { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public string CustomerEmail { get; set; } = string.Empty;

    public string CustomerMobile { get; set; } = string.Empty;

    public ShippingAddressSnapshot ShippingAddress { get; set; } = new();

    public string? CustomerNote { get; set; }

    /// <summary>Client-supplied key making checkout submission idempotent.</summary>
    public string IdempotencyKey { get; set; } = string.Empty;

    public DateTimeOffset PlacedAtUtc { get; set; }

    public DateTimeOffset? PaidAtUtc { get; set; }

    public DateTimeOffset? CancelledAtUtc { get; set; }

    public string? CancellationReason { get; set; }

    public string? Carrier { get; set; }

    public string? TrackingNumber { get; set; }

    public string? TrackingUrl { get; set; }

    public DateOnly? EstimatedDeliveryDate { get; set; }

    public DateTimeOffset? DeliveredAtUtc { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public List<OrderItem> Items { get; } = [];

    public List<OrderStatusHistory> StatusHistory { get; } = [];
}

/// <summary>
/// Line item with a full price snapshot. Later catalogue price changes never alter confirmed orders.
/// </summary>
public sealed class OrderItem : Entity
{
    public Guid OrderId { get; set; }

    public Order Order { get; set; } = null!;

    public Guid ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public Guid VariantId { get; set; }

    public ProductVariant Variant { get; set; } = null!;

    public string ProductName { get; set; } = string.Empty;

    public string VariantName { get; set; } = string.Empty;

    public string Sku { get; set; } = string.Empty;

    public string? ImageUrl { get; set; }

    public decimal UnitBasePrice { get; set; }

    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }

    public decimal TaxRatePercent { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal LineTotal { get; set; }

    public int PriceVersion { get; set; }
}

public sealed class OrderStatusHistory : Entity
{
    public Guid OrderId { get; set; }

    public Order Order { get; set; } = null!;

    public OrderStatus? FromStatus { get; set; }

    public OrderStatus ToStatus { get; set; }

    public Guid? ChangedByUserId { get; set; }

    public string? Note { get; set; }

    public DateTimeOffset ChangedAtUtc { get; set; }
}
