using FluentValidation;

namespace FoodCommerce.Application.Orders;

internal sealed class CancelOrderRequestValidator : AbstractValidator<CancelOrderRequest>
{
    public CancelOrderRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

internal sealed class UpdateOrderFulfilmentRequestValidator : AbstractValidator<UpdateOrderFulfilmentRequest>
{
    public UpdateOrderFulfilmentRequestValidator()
    {
        RuleFor(x => x.Status).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Note).MaximumLength(500);
        RuleFor(x => x.Carrier).MaximumLength(64);
        RuleFor(x => x.TrackingNumber).MaximumLength(64);
        RuleFor(x => x.TrackingUrl).MaximumLength(512);
        RuleFor(x => x.RowVersion).NotEmpty();
    }
}

internal sealed class OrderListQueryValidator : AbstractValidator<OrderListQuery>
{
    public OrderListQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThan(0);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 50);
        RuleFor(x => x.Search).MaximumLength(128);
    }
}