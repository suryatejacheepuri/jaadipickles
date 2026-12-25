using FluentValidation;

namespace FoodCommerce.Application.ShoppingCart;

internal sealed class AddCartItemRequestValidator : AbstractValidator<AddCartItemRequest>
{
    public AddCartItemRequestValidator()
    {
        RuleFor(x => x.VariantId).NotEmpty();
        RuleFor(x => x.Quantity).InclusiveBetween(1, 100);
    }
}

internal sealed class UpdateCartItemQuantityRequestValidator : AbstractValidator<UpdateCartItemQuantityRequest>
{
    public UpdateCartItemQuantityRequestValidator()
    {
        RuleFor(x => x.Quantity).InclusiveBetween(1, 100);
        RuleFor(x => x.RowVersion).NotEmpty();
    }
}

internal sealed class ChangeCartItemVariantRequestValidator : AbstractValidator<ChangeCartItemVariantRequest>
{
    public ChangeCartItemVariantRequestValidator()
    {
        RuleFor(x => x.VariantId).NotEmpty();
        RuleFor(x => x.Quantity).InclusiveBetween(1, 100);
        RuleFor(x => x.RowVersion).NotEmpty();
    }
}

internal sealed class ApplyCartCouponRequestValidator : AbstractValidator<ApplyCartCouponRequest>
{
    public ApplyCartCouponRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
        RuleFor(x => x.RowVersion).NotEmpty();
    }
}

internal sealed class MergeGuestCartRequestValidator : AbstractValidator<MergeGuestCartRequest>
{
    public MergeGuestCartRequestValidator()
    {
        RuleFor(x => x.GuestId).NotEmpty();
    }
}