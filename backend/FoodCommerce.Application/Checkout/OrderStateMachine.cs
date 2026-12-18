using FoodCommerce.Domain.Ordering;
using FoodCommerce.Domain.Payments;

namespace FoodCommerce.Application.Checkout;

public static class OrderStateMachine
{
    public static bool CanRetryPayment(OrderStatus status, PaymentStatus paymentStatus) =>
        status is OrderStatus.PendingPayment or OrderStatus.PaymentFailed
        && paymentStatus is not PaymentStatus.Paid;

    public static void MarkPaid(Order order, DateTimeOffset now)
    {
        if (order.Status is OrderStatus.PendingPayment or OrderStatus.PaymentFailed)
        {
            order.Status = OrderStatus.Confirmed;
        }

        order.PaymentStatus = PaymentStatus.Paid;
        order.PaidAtUtc = now;
    }

    public static void MarkPaymentFailed(Order order, DateTimeOffset now, string? reason)
    {
        order.Status = OrderStatus.PaymentFailed;
        order.PaymentStatus = PaymentStatus.Failed;
        order.CancellationReason = reason;
        order.CancelledAtUtc ??= now;
    }

    public static void ReleaseInventoryOnFailure(Order order, Domain.Catalog.Inventory inventory, int quantity)
    {
        if (inventory.TrackInventory)
        {
            inventory.QuantityReserved = Math.Max(0, inventory.QuantityReserved - quantity);
        }
    }

    public static void CommitInventoryOnCapture(Domain.Catalog.Inventory inventory, int quantity)
    {
        if (inventory.TrackInventory)
        {
            inventory.QuantityOnHand = Math.Max(0, inventory.QuantityOnHand - quantity);
            inventory.QuantityReserved = Math.Max(0, inventory.QuantityReserved - quantity);
        }
    }
}

public static class PaymentStateMachine
{
    public static bool CanStartNewAttempt(PaymentAttemptStatus status) =>
        status is PaymentAttemptStatus.Created
            or PaymentAttemptStatus.Attempted
            or PaymentAttemptStatus.Failed
            or PaymentAttemptStatus.Cancelled;

    public static void MarkCaptured(Payment payment, string providerPaymentId, string? method, DateTimeOffset now)
    {
        payment.ProviderPaymentId = providerPaymentId;
        payment.Status = PaymentAttemptStatus.Captured;
        payment.Method = method;
        payment.CapturedAtUtc = now;
        payment.FailureCode = null;
        payment.FailureReason = null;
    }

    public static void MarkFailed(Payment payment, string? code, string? reason)
    {
        payment.Status = PaymentAttemptStatus.Failed;
        payment.FailureCode = code;
        payment.FailureReason = reason;
    }
}