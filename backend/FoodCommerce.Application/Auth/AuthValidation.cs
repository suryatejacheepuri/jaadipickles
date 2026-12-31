using System.Text.RegularExpressions;
using FluentValidation;

namespace FoodCommerce.Application.Auth;

public static partial class MobileNumbers
{
    /// <summary>
    /// Normalises an Indian mobile number to E.164 (<c>+91XXXXXXXXXX</c>). Accepts 10 digits starting
    /// 6-9, optionally prefixed with <c>+91</c>, <c>91</c> or <c>0</c>, with spaces or dashes.
    /// Returns <c>null</c> when the input is not a valid Indian mobile number.
    /// </summary>
    public static string? NormalizeIndian(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        var compact = Separators().Replace(input.Trim(), string.Empty);
        if (compact.StartsWith("+91", StringComparison.Ordinal))
        {
            compact = compact[3..];
        }
        else if (compact.Length == 12 && compact.StartsWith("91", StringComparison.Ordinal))
        {
            compact = compact[2..];
        }
        else if (compact.Length == 11 && compact.StartsWith('0'))
        {
            compact = compact[1..];
        }

        return IndianMobile().IsMatch(compact) ? "+91" + compact : null;
    }

    [GeneratedRegex(@"[\s\-().]")]
    private static partial Regex Separators();

    [GeneratedRegex("^[6-9][0-9]{9}$")]
    private static partial Regex IndianMobile();
}

public static partial class EmailRules
{
    /// <summary>
    /// Pragmatic address check: one '@', no whitespace, a dotted domain with a 2+ letter TLD.
    /// Deliverability is proven by the verification email, not by syntax.
    /// </summary>
    public static IRuleBuilderOptions<T, string> ValidEmail<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(e => e is not null && EmailPattern().IsMatch(e.Trim())).WithMessage("Enter a valid email address.");

    [GeneratedRegex(@"^[^@\s]+@[A-Za-z0-9](?:[A-Za-z0-9\-]*[A-Za-z0-9])?(?:\.[A-Za-z0-9](?:[A-Za-z0-9\-]*[A-Za-z0-9])?)*\.[A-Za-z]{2,}$")]
    private static partial Regex EmailPattern();
}

public static partial class PasswordPolicy
{
    public const int MinLength = 10;
    public const int MaxLength = 128;

    public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilder<T, string> rule) =>
        rule
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(MinLength).WithMessage($"Password must be at least {MinLength} characters.")
            .MaximumLength(MaxLength).WithMessage($"Password must be at most {MaxLength} characters.")
            .Must(p => p is null || p.Any(char.IsUpper)).WithMessage("Password must contain an uppercase letter.")
            .Must(p => p is null || p.Any(char.IsLower)).WithMessage("Password must contain a lowercase letter.")
            .Must(p => p is null || p.Any(char.IsDigit)).WithMessage("Password must contain a number.")
            .Must(p => p is null || p.Any(c => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c))).WithMessage("Password must contain a symbol.")
            .Must(p => p is null || !RepeatedRun().IsMatch(p)).WithMessage("Password must not repeat the same character 4 or more times in a row.");

    [GeneratedRegex(@"(.)\1{3,}")]
    private static partial Regex RepeatedRun();
}

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.FullName)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Full name is required.")
            .Must(n => n.Trim().Length >= 2).WithMessage("Full name must be at least 2 characters.")
            .MaximumLength(100).WithMessage("Full name must be at most 100 characters.")
            .Matches(@"^[\p{L}\p{M}][\p{L}\p{M} .'\-]*$").WithMessage("Full name can contain letters, spaces, apostrophes, dots and hyphens.");

        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Email is required.")
            .MaximumLength(254).WithMessage("Email must be at most 254 characters.")
            .ValidEmail();

        RuleFor(x => x.MobileNumber)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Mobile number is required.")
            .Must(m => MobileNumbers.NormalizeIndian(m) is not null).WithMessage("Enter a valid 10-digit Indian mobile number.");

        RuleFor(x => x.Password).Cascade(CascadeMode.Stop).StrongPassword();

        RuleFor(x => x.Password)
            .Must((req, password) => !ContainsEmailName(password, req.Email))
            .When(x => !string.IsNullOrEmpty(x.Password))
            .WithMessage("Password must not contain your email name.");

        RuleFor(x => x.ConfirmPassword)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Please confirm your password.")
            .Equal(x => x.Password).WithMessage("Passwords do not match.");
    }

    private static bool ContainsEmailName(string password, string? email)
    {
        var local = email?.Split('@')[0];
        return local is { Length: >= 4 } && password.Contains(local, StringComparison.OrdinalIgnoreCase);
    }
}

public sealed partial class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Email or mobile number is required.")
            .MaximumLength(254)
            .Must(IsEmailOrIndianMobile).WithMessage("Enter a valid email address or 10-digit mobile number.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MaximumLength(PasswordPolicy.MaxLength);
    }

    private static bool IsEmailOrIndianMobile(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var trimmed = value.Trim();
        return trimmed.Contains('@', StringComparison.Ordinal)
            ? LoginEmailPattern().IsMatch(trimmed)
            : MobileNumbers.NormalizeIndian(trimmed) is not null;
    }

    [GeneratedRegex(@"^[^@\s]+@[A-Za-z0-9](?:[A-Za-z0-9\-]*[A-Za-z0-9])?(?:\.[A-Za-z0-9](?:[A-Za-z0-9\-]*[A-Za-z0-9])?)*\.[A-Za-z]{2,}$")]
    private static partial Regex LoginEmailPattern();
}

public sealed class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequest>
{
    public ForgotPasswordRequestValidator()
    {
        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Email is required.")
            .MaximumLength(254)
            .ValidEmail();
    }
}

public sealed class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(x => x.Token).NotEmpty().MaximumLength(256);
        RuleFor(x => x.Password).Cascade(CascadeMode.Stop).StrongPassword();
        RuleFor(x => x.ConfirmPassword)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Please confirm your password.")
            .Equal(x => x.Password).WithMessage("Passwords do not match.");
    }
}

public sealed class VerifyEmailRequestValidator : AbstractValidator<VerifyEmailRequest>
{
    public VerifyEmailRequestValidator() => RuleFor(x => x.Token).NotEmpty().MaximumLength(256);
}
