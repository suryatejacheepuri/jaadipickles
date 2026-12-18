using FluentValidation;
using FoodCommerce.Application.Auth;

namespace FoodCommerce.Application.Catalog;

public sealed class SubscribeNewsletterRequestValidator : AbstractValidator<SubscribeNewsletterRequest>
{
    public SubscribeNewsletterRequestValidator()
    {
        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Email is required.")
            .MaximumLength(254).WithMessage("Email must be at most 254 characters.")
            .ValidEmail();
    }
}