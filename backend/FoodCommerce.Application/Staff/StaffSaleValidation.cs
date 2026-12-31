using FluentValidation;
using FoodCommerce.Application.Auth;

namespace FoodCommerce.Application.Staff;

public sealed class RecordStaffSaleRequestValidator : AbstractValidator<RecordStaffSaleRequest>
{
    public RecordStaffSaleRequestValidator()
    {
        RuleFor(x => x.IdempotencyKey)
            .NotEmpty()
            .MaximumLength(64);

        RuleFor(x => x.CustomerName)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.CustomerMobile)
            .NotEmpty()
            .Must(m => MobileNumbers.NormalizeIndian(m) is not null).WithMessage("Enter a valid customer mobile number.");

        RuleFor(x => x.Lines)
            .NotEmpty().WithMessage("Add at least one product.")
            .Must(l => l.Sum(i => i.Quantity) > 0).WithMessage("Add at least one product.");

        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.VariantId).NotEmpty();
            line.RuleFor(l => l.Quantity).GreaterThan(0).LessThanOrEqualTo(500);
        });

        RuleFor(x => x.Note).MaximumLength(500);
    }
}