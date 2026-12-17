using FoodCommerce.Domain.Common;

namespace FoodCommerce.Domain.Identity;

public static class RefreshTokenRevocationReasons
{
    public const string Rotated = "Rotated";
    public const string Logout = "Logout";
    public const string ReuseDetected = "ReuseDetected";
    public const string PasswordChanged = "PasswordChanged";
    public const string AdminRevoked = "AdminRevoked";
}

/// <summary>
/// A single refresh token in a rotation family. Only the SHA-256 hash of the token is stored;
/// the raw value lives exclusively in the client's HttpOnly cookie.
/// </summary>
public sealed class RefreshToken : Entity, IConcurrencyAware
{
    private RefreshToken()
    {
    }

    public Guid UserId { get; private set; }

    public User User { get; private set; } = null!;

    public string TokenHash { get; private set; } = string.Empty;

    /// <summary>All tokens descended from one sign-in share a family; reuse revokes the family.</summary>
    public Guid FamilyId { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset ExpiresAtUtc { get; private set; }

    /// <summary>Hard upper bound for the family; rotation never extends a session past it.</summary>
    public DateTimeOffset FamilyExpiresAtUtc { get; private set; }

    public string? CreatedByIp { get; private set; }

    public string? UserAgent { get; private set; }

    public DateTimeOffset? RevokedAtUtc { get; private set; }

    public string? RevokedByIp { get; private set; }

    public string? RevocationReason { get; private set; }

    public Guid? ReplacedByTokenId { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public bool IsRevoked => RevokedAtUtc.HasValue;

    public bool IsExpired(DateTimeOffset now) => now >= ExpiresAtUtc || now >= FamilyExpiresAtUtc;

    public bool IsActive(DateTimeOffset now) => !IsRevoked && !IsExpired(now);

    public static RefreshToken Issue(
        Guid userId,
        string tokenHash,
        DateTimeOffset now,
        TimeSpan lifetime,
        TimeSpan familyLifetime,
        string? ipAddress,
        string? userAgent)
    {
        var familyExpiry = now.Add(familyLifetime);
        return Create(userId, tokenHash, Guid.NewGuid(), now, Min(now.Add(lifetime), familyExpiry), familyExpiry, ipAddress, userAgent);
    }

    /// <summary>Revokes this token and returns its successor in the same family.</summary>
    public RefreshToken Rotate(string newTokenHash, DateTimeOffset now, TimeSpan lifetime, string? ipAddress, string? userAgent)
    {
        if (!IsActive(now))
        {
            throw new DomainException("Only an active refresh token can be rotated.");
        }

        var successor = Create(UserId, newTokenHash, FamilyId, now, Min(now.Add(lifetime), FamilyExpiresAtUtc), FamilyExpiresAtUtc, ipAddress, userAgent);
        Revoke(now, ipAddress, RefreshTokenRevocationReasons.Rotated);
        ReplacedByTokenId = successor.Id;
        return successor;
    }

    /// <summary>
    /// Issues a sibling for a token that was rotated moments ago by a concurrent request from the same
    /// browser (e.g. two tabs refreshing together). The caller decides whether the race is benign.
    /// </summary>
    public RefreshToken IssueSiblingAfterConcurrentRotation(string newTokenHash, DateTimeOffset now, TimeSpan lifetime, string? ipAddress, string? userAgent)
    {
        if (RevocationReason != RefreshTokenRevocationReasons.Rotated || IsExpired(now))
        {
            throw new DomainException("Only a recently rotated, unexpired token can be re-issued.");
        }

        return Create(UserId, newTokenHash, FamilyId, now, Min(now.Add(lifetime), FamilyExpiresAtUtc), FamilyExpiresAtUtc, ipAddress, userAgent);
    }

    public void Revoke(DateTimeOffset now, string? ipAddress, string reason)
    {
        if (IsRevoked)
        {
            return;
        }

        RevokedAtUtc = now;
        RevokedByIp = ipAddress;
        RevocationReason = reason;
    }

    private static RefreshToken Create(
        Guid userId,
        string tokenHash,
        Guid familyId,
        DateTimeOffset now,
        DateTimeOffset expiresAt,
        DateTimeOffset familyExpiresAt,
        string? ipAddress,
        string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(tokenHash))
        {
            throw new DomainException("Token hash is required.");
        }

        // Id is assigned eagerly so a predecessor can reference its successor before saving.
        return new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = tokenHash,
            FamilyId = familyId,
            CreatedAtUtc = now,
            ExpiresAtUtc = expiresAt,
            FamilyExpiresAtUtc = familyExpiresAt,
            CreatedByIp = Truncate(ipAddress, 64),
            UserAgent = Truncate(userAgent, 512),
        };
    }

    private static DateTimeOffset Min(DateTimeOffset a, DateTimeOffset b) => a <= b ? a : b;

    private static string? Truncate(string? value, int max) =>
        value is null ? null : value.Length <= max ? value : value[..max];
}
