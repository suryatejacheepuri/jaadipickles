namespace FoodCommerce.Application.Auth;

public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    /// <summary>Consecutive failed sign-ins before the account is temporarily locked.</summary>
    public int MaxFailedSignInAttempts { get; set; } = 5;

    public TimeSpan LockoutDuration { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>Upper bound for progressive lockout duration (doubling per streak, capped).</summary>
    public TimeSpan MaxLockoutDuration { get; set; } = TimeSpan.FromHours(2);

    /// <summary>After this many lockouts in the rolling window, further failures do not lock the account.</summary>
    public int MaxLockoutsPerRollingDay { get; set; } = 3;

    public TimeSpan LockoutRollingWindow { get; set; } = TimeSpan.FromHours(24);

    /// <summary>Delay added after each failed password check to slow credential stuffing (milliseconds cap).</summary>
    public int MaxSignInFailureDelayMilliseconds { get; set; } = 8000;

    /// <summary>Sliding lifetime of each refresh token.</summary>
    public TimeSpan RefreshTokenLifetime { get; set; } = TimeSpan.FromDays(7);

    /// <summary>Absolute session lifetime; rotation never extends a session beyond this.</summary>
    public TimeSpan RefreshTokenFamilyLifetime { get; set; } = TimeSpan.FromDays(30);

    /// <summary>
    /// Window in which presenting a just-rotated token (e.g. two tabs refreshing at once) is treated
    /// as a benign race rather than token theft. Zero disables the grace window.
    /// </summary>
    public TimeSpan RefreshTokenReuseGracePeriod { get; set; } = TimeSpan.FromSeconds(15);

    public TimeSpan EmailVerificationTokenLifetime { get; set; } = TimeSpan.FromHours(24);

    public TimeSpan PasswordResetTokenLifetime { get; set; } = TimeSpan.FromHours(1);

    /// <summary>Public origin of the storefront, used to build links in emails.</summary>
    public Uri PublicAppUrl { get; set; } = new("http://localhost:4200");
}
