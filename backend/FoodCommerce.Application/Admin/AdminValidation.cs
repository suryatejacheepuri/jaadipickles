using FluentValidation;
using FoodCommerce.Application.Catalog;
using FoodCommerce.Application.Security;

namespace FoodCommerce.Application.Admin;

internal sealed class UpsertAdminCategoryValidator : AbstractValidator<UpsertAdminCategoryRequest>
{
    public UpsertAdminCategoryValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Slug).MaximumLength(120).When(x => !string.IsNullOrWhiteSpace(x.Slug));
        RuleFor(x => x.DisplayOrder).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ImageUrl).Must(u => SafeHttpUrlRules.IsAllowedHttpUrl(u, required: false)).WithMessage("Image URL must be http(s).");
        RuleFor(x => x.BannerImageUrl).Must(u => SafeHttpUrlRules.IsAllowedHttpUrl(u, required: false)).WithMessage("Banner URL must be http(s).");
    }
}

internal sealed class UpdateVariantPriceValidator : AbstractValidator<UpdateVariantPriceRequest>
{
    public UpdateVariantPriceValidator()
    {
        RuleFor(x => x).Must(x => VariantPriceRules.Validate(x.BasePrice, x.SellingPrice, x.DiscountPrice) is null)
            .WithMessage("Prices must satisfy discount ≤ selling ≤ base.");
        RuleFor(x => x.Reason).MaximumLength(256);
    }
}

internal sealed class UpsertAdminBannerValidator : AbstractValidator<UpsertAdminBannerRequest>
{
    public UpsertAdminBannerValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(160);
        RuleFor(x => x.DesktopImageUrl).NotEmpty().MaximumLength(1024)
            .Must(u => SafeHttpUrlRules.IsAllowedHttpUrl(u, required: true)).WithMessage("Desktop image URL must be http(s).");
        RuleFor(x => x.MobileImageUrl).Must(u => SafeHttpUrlRules.IsAllowedHttpUrl(u, required: false)).WithMessage("Mobile image URL must be http(s).");
        RuleFor(x => x.AltText).NotEmpty().MaximumLength(256);
        RuleFor(x => x.LinkUrl).MaximumLength(1024).Must(u => SafeHttpUrlRules.IsAllowedHttpUrl(u, required: false)).WithMessage("Link URL must be http(s).");
    }
}

internal sealed class UpsertAdminProductValidator : AbstractValidator<UpsertAdminProductRequest>
{
    public UpsertAdminProductValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.Variants).NotEmpty().WithMessage("At least one variant is required.");
        RuleForEach(x => x.Variants).ChildRules(v =>
        {
            v.RuleFor(x => x.Sku).NotEmpty().MaximumLength(64);
            v.RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
            v.RuleFor(x => x).Must(x => VariantPriceRules.Validate(x.BasePrice, x.SellingPrice, x.DiscountPrice) is null)
                .WithMessage("Variant prices must satisfy discount ≤ selling ≤ base.");
        });
        RuleFor(x => x.Variants).Must(v => v.Count(x => x.IsDefault) == 1).WithMessage("Exactly one variant must be default.");
    }
}