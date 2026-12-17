namespace FoodCommerce.Application.Auth;

public sealed record RegisterRequest(
    string FullName,
    string Email,
    string MobileNumber,
    string Password,
    string ConfirmPassword);

public sealed record LoginRequest(string Email, string Password);

public sealed record ForgotPasswordRequest(string Email);

public sealed record ResetPasswordRequest(string Token, string Password, string ConfirmPassword);

public sealed record VerifyEmailRequest(string Token);

public sealed record UserProfile(
    Guid Id,
    string FullName,
    string Email,
    string MobileNumber,
    bool EmailVerified,
    IReadOnlyList<string> Roles);

/// <summary>
/// Result of a successful sign-in or refresh. <see cref="RefreshToken"/> is the raw secret and must
/// only ever be written to an HttpOnly cookie, never into a response body.
/// </summary>
public sealed record AuthSession(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAtUtc,
    UserProfile User);

public static class AuthErrorCodes
{
    public const string InvalidCredentials = "auth.invalid_credentials";
    public const string AccountLocked = "auth.account_locked";
    public const string AccountDisabled = "auth.account_disabled";
    public const string EmailTaken = "auth.email_taken";
    public const string MobileTaken = "auth.mobile_taken";
    public const string InvalidRefreshToken = "auth.invalid_refresh_token";
    public const string InvalidOrExpiredToken = "auth.invalid_or_expired_token";
    public const string UserNotFound = "auth.user_not_found";
}
