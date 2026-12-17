using FoodCommerce.Application.Auth;

namespace FoodCommerce.UnitTests.Application;

public sealed class AuthValidationTests
{
    private const string StrongPassword = "Mango&Chilli2026";
    private readonly RegisterRequestValidator _register = new();

    private static RegisterRequest Valid(string? password = null, string? email = null, string? mobile = null, string? name = null) =>
        new(name ?? "Asha Rao", email ?? "asha@example.com", mobile ?? "9876543210", password ?? StrongPassword, password ?? StrongPassword);

    [Theory]
    [InlineData("9876543210", "+919876543210")]
    [InlineData("+91 98765 43210", "+919876543210")]
    [InlineData("+91-98765-43210", "+919876543210")]
    [InlineData("919876543210", "+919876543210")]
    [InlineData("09876543210", "+919876543210")]
    [InlineData("(987) 654-3210", "+919876543210")]
    [InlineData("6000000000", "+916000000000")]
    public void Normalises_valid_indian_mobiles_to_e164(string input, string expected) =>
        Assert.Equal(expected, MobileNumbers.NormalizeIndian(input));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("12345")]
    [InlineData("5876543210")]
    [InlineData("98765432101")]
    [InlineData("+1 415 555 0100")]
    [InlineData("98765abcde")]
    public void Rejects_invalid_mobiles(string? input) => Assert.Null(MobileNumbers.NormalizeIndian(input));

    [Fact]
    public void Valid_registration_passes() => Assert.True(_register.Validate(Valid()).IsValid);

    [Theory]
    [InlineData("Short1!", "at least 10")]
    [InlineData("alllowercase1!", "uppercase")]
    [InlineData("ALLUPPERCASE1!", "lowercase")]
    [InlineData("NoDigitsHere!!", "number")]
    [InlineData("NoSymbols12345", "symbol")]
    [InlineData("Aaaaa1!bcdefg", "repeat")]
    public void Weak_passwords_are_rejected_with_specific_message(string password, string expectedFragment)
    {
        var result = _register.Validate(Valid(password));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Password" && e.ErrorMessage.Contains(expectedFragment, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Overlong_password_is_rejected()
    {
        var password = "Aa1!" + new string('x', 130);
        Assert.False(_register.Validate(Valid(password)).IsValid);
    }

    [Fact]
    public void Password_containing_email_name_is_rejected()
    {
        var result = _register.Validate(Valid("Ashwini@2026Pickles", email: "ashwini@example.com"));
        Assert.Contains(result.Errors, e => e.ErrorMessage.Contains("email name", StringComparison.Ordinal));
    }

    [Fact]
    public void Mismatched_confirmation_is_rejected()
    {
        var request = Valid() with { ConfirmPassword = "Different&Pass2026" };
        var result = _register.Validate(request);
        Assert.Contains(result.Errors, e => e.PropertyName == "ConfirmPassword");
    }

    [Theory]
    [InlineData("plainaddress")]
    [InlineData("missing-at.example.com")]
    [InlineData("a@b")]
    [InlineData("a@b.c")]
    [InlineData("a b@example.com")]
    [InlineData("a@@example.com")]
    public void Invalid_emails_are_rejected(string email) =>
        Assert.Contains(_register.Validate(Valid(email: email)).Errors, e => e.PropertyName == "Email");

    [Theory]
    [InlineData("A")]
    [InlineData("1234")]
    [InlineData("<script>")]
    public void Invalid_names_are_rejected(string name) =>
        Assert.Contains(_register.Validate(Valid(name: name)).Errors, e => e.PropertyName == "FullName");

    [Theory]
    [InlineData("Ravi D'Souza")]
    [InlineData("Lakshmi N. Iyer")]
    [InlineData("Anne-Marie")]
    [InlineData("सूर्या तेजा")]
    public void International_names_are_accepted(string name) =>
        Assert.True(_register.Validate(Valid(name: name)).IsValid);

    [Fact]
    public void Missing_fields_produce_errors_for_each_field()
    {
        var result = _register.Validate(new RegisterRequest(null!, null!, null!, null!, null!));
        var fields = result.Errors.Select(e => e.PropertyName).Distinct().ToList();
        Assert.Equal(["FullName", "Email", "MobileNumber", "Password", "ConfirmPassword"], fields);
    }

    [Fact]
    public void Login_requires_email_and_password()
    {
        var validator = new LoginRequestValidator();
        Assert.False(validator.Validate(new LoginRequest("", "")).IsValid);
        Assert.True(validator.Validate(new LoginRequest("asha@example.com", "anything")).IsValid);
    }

    [Fact]
    public void Reset_password_enforces_policy_and_confirmation()
    {
        var validator = new ResetPasswordRequestValidator();
        Assert.False(validator.Validate(new ResetPasswordRequest("t", "weak", "weak")).IsValid);
        Assert.False(validator.Validate(new ResetPasswordRequest("t", StrongPassword, "other")).IsValid);
        Assert.True(validator.Validate(new ResetPasswordRequest("t", StrongPassword, StrongPassword)).IsValid);
    }
}
