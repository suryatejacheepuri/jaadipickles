using FoodCommerce.Domain.Common;
using FoodCommerce.Domain.Ordering;

namespace FoodCommerce.Domain.Payments;

/// <summary>Payment attempt lifecycle (one order may have several attempts).</summary>
public enum PaymentAttemptStatus
{
    Created = 1,
    Attempted = 2,
    Authorized = 3,
    Captured = 4,
    Failed = 5,
    Cancelled = 6,
    Refunded = 7,
    PartiallyRefunded = 8,
}

public enum PaymentTransactionType
{
    ProviderOrderCreated = 1,
    CheckoutCallback = 2,
    Webhook = 3,
    Capture = 4,
    Refund = 5,
    StatusPoll = 6,
}

public enum RefundStatus
{
    Requested = 1,
    Pending = 2,
    Processed = 3,
    Failed = 4,
}

public sealed class Payment : AuditableEntity, IConcurrencyAware
{
    public Guid OrderId { get; set; }

    public Order Order { get; set; } = null!;

    public string Provider { get; set; } = "Razorpay";

    /// <summary>Razorpay order id (order_xxx). Unique.</summary>
    public string? ProviderOrderId { get; set; }

    /// <summary>Razorpay payment id (pay_xxx) once known.</summary>
    public string? ProviderPaymentId { get; set; }

    public decimal Amount { get; set; }

    public string Currency { get; set; } = "INR";

    public PaymentAttemptStatus Status { get; set; } = PaymentAttemptStatus.Created;

    public int AttemptNumber { get; set; } = 1;

    public string? Method { get; set; }

    public string? FailureCode { get; set; }

    public string? FailureReason { get; set; }

    public DateTimeOffset? CapturedAtUtc { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public List<PaymentTransaction> Transactions { get; } = [];

    public List<Refund> Refunds { get; } = [];
}

/// <summary>
/// Append-only log of every interaction with the payment provider. The unique
/// <see cref="ProviderEventId"/> makes webhook processing idempotent.
/// </summary>
public sealed class PaymentTransaction : Entity
{
    public Guid PaymentId { get; set; }

    public Payment Payment { get; set; } = null!;

    public PaymentTransactionType Type { get; set; }

    public string? ProviderEventId { get; set; }

    public string? EventName { get; set; }

    public string? ProviderPaymentId { get; set; }

    public decimal? Amount { get; set; }

    public string? Status { get; set; }

    public bool SignatureVerified { get; set; }

    public string? RawPayload { get; set; }

    public DateTimeOffset ReceivedAtUtc { get; set; }

    public DateTimeOffset? ProcessedAtUtc { get; set; }

    public string? ProcessingError { get; set; }
}

public sealed class Refund : AuditableEntity
{
    public Guid PaymentId { get; set; }

    public Payment Payment { get; set; } = null!;

    public Guid OrderId { get; set; }

    public Order Order { get; set; } = null!;

    public string? ProviderRefundId { get; set; }

    public decimal Amount { get; set; }

    public string Currency { get; set; } = "INR";

    public RefundStatus Status { get; set; } = RefundStatus.Requested;

    public string? Reason { get; set; }

    public Guid? RequestedByUserId { get; set; }

    public string IdempotencyKey { get; set; } = string.Empty;

    public DateTimeOffset? ProcessedAtUtc { get; set; }

    public string? FailureReason { get; set; }
}
