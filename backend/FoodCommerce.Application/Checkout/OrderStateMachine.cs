using FoodCommerce.Domain.Ordering;
using FoodCommerce.Domain.Payments;

namespace FoodCommerce.Application.Checkout;

public static class OrderStateMachine
{
    public static bool CanRetryPayment(OrderStatus status, PaymentStatus paymentStatus) =>
        status is OrderStatus.PendingPayment or OrderStatus.PaymentFailed
        && paymentStatus is not PaymentStatus.Paid;

    public static bool CanCustomerCancel(OrderStatus status, PaymentStatus paymentStatus)
    {
        if (status is OrderStatus.Cancelled or OrderStatus.Shipped or OrderStatus.OutForDelivery or OrderStatus.Delivered or OrderStatus.Returned)
        {
            return false;
        }

        return status is OrderStatus.PendingPayment or OrderStatus.PaymentFailed
            || (status is OrderStatus.Confirmed or OrderStatus.Processing
                && paymentStatus is PaymentStatus.Paid or PaymentStatus.PartiallyRefunded);
    }

    public static bool CanAdminCancel(OrderStatus status) =>
        status is not OrderStatus.Cancelled and not OrderStatus.Delivered and not OrderStatus.Returned;

    public static bool TryParseStatus(string value, out OrderStatus status) =>
        Enum.TryParse(value, ignoreCase: true, out status);

    public static bool IsFulfilmentStatus(OrderStatus status) =>
        status is OrderStatus.Confirmed
            or OrderStatus.Processing
            or OrderStatus.Packed
            or OrderStatus.Shipped
            or OrderStatus.OutForDelivery
            or OrderStatus.Delivered;

    public static bool CanTransitionFulfilment(OrderStatus from, OrderStatus to)
    {
        if (from == to)
        {
            return true;
        }

        return (from, to) switch
        {
            (OrderStatus.Confirmed, OrderStatus.Processing) => true,
            (OrderStatus.Processing, OrderStatus.Packed) => true,
            (OrderStatus.Packed, OrderStatus.Shipped) => true,
            (OrderStatus.Shipped, OrderStatus.OutForDelivery) => true,
            (OrderStatus.OutForDelivery, OrderStatus.Delivered) => true,
            (OrderStatus.Confirmed, OrderStatus.Cancelled) => true,
            (OrderStatus.Processing, OrderStatus.Cancelled) => true,
            (OrderStatus.Packed, OrderStatus.Cancelled) => true,
            _ => false,
        };
    }

    public static void MarkPaid(Order order, DateTimeOffset now)
    {
        var from = order.Status;
        if (order.Status is OrderStatus.PendingPayment or OrderStatus.PaymentFailed)
        {
            order.Status = OrderStatus.Confirmed;
        }

        order.PaymentStatus = PaymentStatus.Paid;
        order.PaidAtUtc = now;
        order.EstimatedDeliveryDate ??= EstimateDeliveryDate(now);
        order.CancelledAtUtc = null;
        order.CancellationReason = null;
        RecordStatusChange(order, from, order.Status, null, now, "Payment captured");
    }

    public static void MarkPaymentFailed(Order order, DateTimeOffset now, string? reason)
    {
        var from = order.Status;
        order.Status = OrderStatus.PaymentFailed;
        order.PaymentStatus = PaymentStatus.Failed;
        order.CancellationReason = reason;
        order.CancelledAtUtc ??= now;
        RecordStatusChange(order, from, order.Status, null, now, reason);
    }

    public static void Cancel(Order order, DateTimeOffset now, string reason, Guid? actorUserId)
    {
        var from = order.Status;
        order.Status = OrderStatus.Cancelled;
        order.CancellationReason = reason.Trim();
        order.CancelledAtUtc = now;
        if (order.PaymentStatus is PaymentStatus.Pending or PaymentStatus.Failed)
        {
            order.PaymentStatus = PaymentStatus.Failed;
        }

        RecordStatusChange(order, from, order.Status, actorUserId, now, reason.Trim());
    }

    public static void ApplyFulfilmentUpdate(
        Order order,
        OrderStatus toStatus,
        Guid actorUserId,
        DateTimeOffset now,
        string? note,
        string? carrier,
        string? trackingNumber,
        string? trackingUrl,
        DateOnly? estimatedDeliveryDate)
    {
        var from = order.Status;
        if (from != toStatus)
        {
            order.Status = toStatus;
            RecordStatusChange(order, from, toStatus, actorUserId, now, note);
        }

        if (!string.IsNullOrWhiteSpace(carrier))
        {
            order.Carrier = carrier.Trim();
        }

        if (!string.IsNullOrWhiteSpace(trackingNumber))
        {
            order.TrackingNumber = trackingNumber.Trim();
        }

        if (!string.IsNullOrWhiteSpace(trackingUrl))
        {
            order.TrackingUrl = trackingUrl.Trim();
        }

        if (estimatedDeliveryDate is not null)
        {
            order.EstimatedDeliveryDate = estimatedDeliveryDate;
        }

        if (toStatus == OrderStatus.Delivered)
        {
            order.DeliveredAtUtc ??= now;
        }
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

    public static void RestoreInventoryOnCancel(Domain.Catalog.Inventory inventory, int quantity, bool capturedPayment)
    {
        if (!inventory.TrackInventory)
        {
            return;
        }

        if (capturedPayment)
        {
            inventory.QuantityOnHand += quantity;
        }
        else
        {
            inventory.QuantityReserved = Math.Max(0, inventory.QuantityReserved - quantity);
        }
    }

    public static DateOnly EstimateDeliveryDate(DateTimeOffset fromUtc) =>
        DateOnly.FromDateTime(fromUtc.AddDays(5).UtcDateTime);

    private static void RecordStatusChange(
        Order order,
        OrderStatus from,
        OrderStatus to,
        Guid? actorUserId,
        DateTimeOffset now,
        string? note)
    {
        if (from == to)
        {
            return;
        }

        order.StatusHistory.Add(new OrderStatusHistory
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            FromStatus = from,
            ToStatus = to,
            ChangedByUserId = actorUserId,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            ChangedAtUtc = now,
        });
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