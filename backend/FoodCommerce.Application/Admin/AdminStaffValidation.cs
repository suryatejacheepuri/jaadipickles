using FluentValidation;
using FoodCommerce.Application.Auth;

namespace FoodCommerce.Application.Admin;

public sealed class CreateStaffRequestValidator : AbstractValidator<CreateStaffRequest>
{
    public CreateStaffRequestValidator()
    {
        RuleFor(x => x.FullName)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Full name is required.")
            .Must(n => n.Trim().Length >= 2).WithMessage("Full name must be at least 2 characters.")
            .MaximumLength(100);

        RuleFor(x => x.MobileNumber)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Mobile number is required.")
            .Must(m => MobileNumbers.NormalizeIndian(m) is not null).WithMessage("Enter a valid 10-digit Indian mobile number.");

        RuleFor(x => x.Password).Cascade(CascadeMode.Stop).StrongPassword();
        RuleFor(x => x.ConfirmPassword)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Equal(x => x.Password).WithMessage("Passwords do not match.");
    }
}

public sealed class ResetStaffPasswordRequestValidator : AbstractValidator<ResetStaffPasswordRequest>
{
    public ResetStaffPasswordRequestValidator()
    {
        RuleFor(x => x.Password).Cascade(CascadeMode.Stop).StrongPassword();
        RuleFor(x => x.ConfirmPassword)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Equal(x => x.Password).WithMessage("Passwords do not match.");
    }
}