using FoodCommerce.Domain.Common;

namespace FoodCommerce.Domain.Identity;

public enum UserStatus
{
    Active = 1,
    Suspended = 2,
    Deactivated = 3,
}

public sealed class User : AuditableEntity, IConcurrencyAware
{
    private readonly List<UserRole> _roles = [];
    private readonly List<RefreshToken> _refreshTokens = [];

    private User()
    {
    }

    public string FullName { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    /// <summary>Lower-cased, trimmed email used for uniqueness and lookups.</summary>
    public string NormalizedEmail { get; private set; } = string.Empty;

    /// <summary>Mobile number in E.164 format (for example <c>+919876543210</c>).</summary>
    public string MobileNumber { get; private set; } = string.Empty;

    public bool EmailConfirmed { get; private set; }

    public DateTimeOffset? EmailConfirmedAtUtc { get; private set; }

    public bool MobileConfirmed { get; private set; }

    public string PasswordHash { get; private set; } = string.Empty;

    public DateTimeOffset PasswordChangedAtUtc { get; private set; }

    /// <summary>Rotated whenever credentials change; lets issued artefacts be invalidated.</summary>
    public string SecurityStamp { get; private set; } = string.Empty;

    public UserStatus Status { get; private set; } = UserStatus.Active;

    public int AccessFailedCount { get; private set; }

    /// <summary>How many times this account has been locked; drives progressive lockout length.</summary>
    public int LockoutStreak { get; private set; }

    public DateTimeOffset? LockoutEndUtc { get; private set; }

    public DateTimeOffset? LastLoginAtUtc { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public IReadOnlyCollection<UserRole> Roles => _roles;

    public IReadOnlyCollection<RefreshToken> RefreshTokens => _refreshTokens;

    /// <summary>Synthetic email for counter staff accounts (not used for sign-in).</summary>
    public static string StaffInternalEmail(string mobileE164) =>
        $"staff.{mobileE164.TrimStart('+')}@internal.jaadipickles.local";

    /// <summary>Synthetic email for walk-in customers captured at the stall.</summary>
    public static string WalkInCustomerEmail(string mobileE164) =>
        $"walkin.{mobileE164.TrimStart('+')}@walkin.jaadipickles.local";

    public static User RegisterStaff(string fullName, string mobileNumber, string passwordHash, DateTimeOffset now) =>
        Register(fullName, StaffInternalEmail(mobileNumber), mobileNumber, passwordHash, now);

    public static User RegisterWalkInCustomer(string fullName, string mobileNumber, string passwordHash, DateTimeOffset now) =>
        Register(fullName, WalkInCustomerEmail(mobileNumber), mobileNumber, passwordHash, now);

    public void UpdateWalkInProfile(string fullName, DateTimeOffset now)
    {
        if (!string.IsNullOrWhiteSpace(fullName))
        {
            FullName = fullName.Trim();
        }

        UpdatedAtUtc = now;
    }

    public static User Register(string fullName, string email, string mobileNumber, string passwordHash, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new DomainException("Full name is required.");
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new DomainException("Email is required.");
        }

        if (string.IsNullOrWhiteSpace(mobileNumber) || !mobileNumber.StartsWith('+'))
        {
            throw new DomainException("Mobile number must be in E.164 format.");
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("Password hash is required.");
        }

        return new User
        {
            FullName = fullName.Trim(),
            Email = email.Trim(),
            NormalizedEmail = NormalizeEmail(email),
            MobileNumber = mobileNumber,
            PasswordHash = passwordHash,
            PasswordChangedAtUtc = now,
            SecurityStamp = NewSecurityStamp(),
            Status = UserStatus.Active,
            CreatedAtUtc = now,
        };
    }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public bool IsLockedOut(DateTimeOffset now) => LockoutEndUtc is { } end && end > now;

    public bool CanSignIn => Status == UserStatus.Active;

    public void AssignRole(Role role, DateTimeOffset now)
    {
        if (_roles.Exists(r => r.RoleId == role.Id))
        {
            return;
        }

        _roles.Add(new UserRole(Id, role, now));
    }

    /// <summary>
    /// Records a failed sign-in. Locks the account for <paramref name="lockoutDuration"/> once
    /// <paramref name="maxFailedAttempts"/> consecutive failures are reached.
    /// </summary>
    /// <returns><c>true</c> when this failure caused a lockout.</returns>
    public bool RecordFailedSignIn(
        DateTimeOffset now,
        int maxFailedAttempts,
        TimeSpan baseLockoutDuration,
        TimeSpan maxLockoutDuration)
    {
        if (maxFailedAttempts <= 0)
        {
            throw new DomainException("Max failed attempts must be positive.");
        }

        if (LockoutEndUtc is { } end && end <= now)
        {
            // Previous lockout elapsed: start a fresh window.
            LockoutEndUtc = null;
            AccessFailedCount = 0;
        }

        AccessFailedCount++;
        if (AccessFailedCount < maxFailedAttempts)
        {
            return false;
        }

        LockoutStreak++;
        var multiplier = Math.Pow(2, Math.Min(LockoutStreak - 1, 4));
        var durationTicks = (long)Math.Min(baseLockoutDuration.Ticks * multiplier, maxLockoutDuration.Ticks);
        LockoutEndUtc = now.Add(TimeSpan.FromTicks(durationTicks));
        AccessFailedCount = 0;
        return true;
    }

    /// <summary>
    /// Increments failed attempts but never locks the account. Used when lockout would exceed the daily
    /// lockout budget for abuse protection.
    /// </summary>
    public void RecordFailedSignInWithoutLockout(DateTimeOffset now, int maxFailedAttempts)
    {
        if (maxFailedAttempts <= 0)
        {
            throw new DomainException("Max failed attempts must be positive.");
        }

        if (LockoutEndUtc is { } end && end <= now)
        {
            LockoutEndUtc = null;
            AccessFailedCount = 0;
        }

        AccessFailedCount = Math.Min(AccessFailedCount + 1, maxFailedAttempts - 1);
    }

    public void RecordSuccessfulSignIn(DateTimeOffset now)
    {
        AccessFailedCount = 0;
        LockoutEndUtc = null;
        LockoutStreak = 0;
        LastLoginAtUtc = now;
    }

    public void ConfirmEmail(DateTimeOffset now)
    {
        if (EmailConfirmed)
        {
            return;
        }

        EmailConfirmed = true;
        EmailConfirmedAtUtc = now;
    }

    public void ChangePasswordHash(string passwordHash, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("Password hash is required.");
        }

        PasswordHash = passwordHash;
        PasswordChangedAtUtc = now;
        SecurityStamp = NewSecurityStamp();
        AccessFailedCount = 0;
        LockoutEndUtc = null;
    }

    /// <summary>Upgrades the stored hash (e.g. after a work-factor increase) without rotating the security stamp.</summary>
    public void UpgradePasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new DomainException("Password hash is required.");
        }

        PasswordHash = passwordHash;
    }

    public void Suspend() => Status = UserStatus.Suspended;

    public void Reactivate() => Status = UserStatus.Active;

    private static string NewSecurityStamp() => Guid.NewGuid().ToString("N");
}
