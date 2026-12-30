using FluentValidation;
using FoodCommerce.Application.Auth;

namespace FoodCommerce.Application.Checkout;

internal sealed class UpsertAddressRequestValidator : AbstractValidator<UpsertAddressRequest>
{
    public UpsertAddressRequestValidator()
    {
        RuleFor(x => x.Label).NotEmpty().MaximumLength(32);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.MobileNumber).Must(m => MobileNumbers.NormalizeIndian(m) is not null).WithMessage("Enter a valid Indian mobile number (+91, 10 digits).");
        RuleFor(x => x.Line1).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Line2).MaximumLength(200);
        RuleFor(x => x.Landmark).MaximumLength(120);
        RuleFor(x => x.City).NotEmpty().MaximumLength(80);
        RuleFor(x => x.State).NotEmpty().MaximumLength(80);
        RuleFor(x => x.PostalCode)
            .Matches(@"^[A-Za-z0-9][A-Za-z0-9\s\-]{0,9}$")
            .WithMessage("Enter a valid postal or ZIP code (up to 10 characters).");
        RuleFor(x => x.CountryCode).Equal("IN");
    }
}

internal sealed class PlaceOrderRequestValidator : AbstractValidator<PlaceOrderRequest>
{
    public PlaceOrderRequestValidator()
    {
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(64);
        RuleFor(x => x.CustomerNote).MaximumLength(500);
        RuleFor(x => x.CartRowVersion).NotEmpty();
        RuleFor(x => x.Address)
            .Must(a => a.AddressId is not null ^ a.NewAddress is not null)
            .WithMessage("Select a saved address or enter a new delivery address.");
        RuleFor(x => x.Address.NewAddress!)
            .SetValidator(new UpsertAddressRequestValidator())
            .When(x => x.Address.NewAddress is not null);
    }
}

internal sealed class VerifyPaymentRequestValidator : AbstractValidator<VerifyPaymentRequest>
{
    public VerifyPaymentRequestValidator()
    {
        RuleFor(x => x.OrderId).NotEmpty();
        RuleFor(x => x.RazorpayPaymentId).NotEmpty().MaximumLength(64);
        RuleFor(x => x.RazorpayOrderId).NotEmpty().MaximumLength(64);
        RuleFor(x => x.RazorpaySignature).NotEmpty().MaximumLength(128);
    }
}

internal sealed class RefundRequestValidator : AbstractValidator<RefundRequest>
{
    public RefundRequestValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(64);
    }
}