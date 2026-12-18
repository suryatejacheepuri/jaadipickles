using FoodCommerce.Application.Checkout;
using FoodCommerce.Domain.Ordering;

namespace FoodCommerce.UnitTests.Application;

public sealed class OrderStateMachineTests
{
    [Theory]
    [InlineData(OrderStatus.PendingPayment, PaymentStatus.Pending, true)]
    [InlineData(OrderStatus.Confirmed, PaymentStatus.Paid, true)]
    [InlineData(OrderStatus.Shipped, PaymentStatus.Paid, false)]
    [InlineData(OrderStatus.Cancelled, PaymentStatus.Paid, false)]
    public void Customer_cancel_rules(OrderStatus status, PaymentStatus payment, bool expected) =>
        Assert.Equal(expected, OrderStateMachine.CanCustomerCancel(status, payment));

    [Theory]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Processing, true)]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Shipped, false)]
    [InlineData(OrderStatus.Packed, OrderStatus.Shipped, true)]
    public void Fulfilment_transitions(OrderStatus from, OrderStatus to, bool expected) =>
        Assert.Equal(expected, OrderStateMachine.CanTransitionFulfilment(from, to));

    [Fact]
    public void Mark_paid_sets_estimated_delivery()
    {
        var order = new Order { Id = Guid.NewGuid(), Status = OrderStatus.PendingPayment };
        var now = new DateTimeOffset(2026, 12, 18, 10, 0, 0, TimeSpan.Zero);
        OrderStateMachine.MarkPaid(order, now);
        Assert.Equal(OrderStatus.Confirmed, order.Status);
        Assert.NotNull(order.EstimatedDeliveryDate);
        Assert.Single(order.StatusHistory);
    }
}