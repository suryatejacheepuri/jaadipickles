using FoodCommerce.Domain.Common;

namespace FoodCommerce.Domain.Identity;

public enum SecurityTokenPurpose
{
    EmailVerification = 1,
    PasswordReset = 2,
}

/// <summary>
/// Single-use, expiring token for out-of-band flows (email verification, password reset).
/// Only the hash is persisted.
/// </summary>
public sealed class UserSecurityToken : Entity
{
    private UserSecurityToken()
    {
    }

    public Guid UserId { get; private set; }

    public User User { get; private set; } = null!;

    public SecurityTokenPurpose Purpose { get; private set; }

    public string TokenHash { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset ExpiresAtUtc { get; private set; }

    public DateTimeOffset? ConsumedAtUtc { get; private set; }

    public bool IsUsable(DateTimeOffset now) => ConsumedAtUtc is null && now < ExpiresAtUtc;

    public static UserSecurityToken Create(Guid userId, SecurityTokenPurpose purpose, string tokenHash, DateTimeOffset now, TimeSpan lifetime) =>
        new()
        {
            UserId = userId,
            Purpose = purpose,
            TokenHash = tokenHash,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.Add(lifetime),
        };

    public static UserSecurityToken Create(User user, SecurityTokenPurpose purpose, string tokenHash, DateTimeOffset now, TimeSpan lifetime)
    {
        var token = Create(user.Id, purpose, tokenHash, now, lifetime);
        token.User = user;
        return token;
    }

    public void Consume(DateTimeOffset now)
    {
        if (!IsUsable(now))
        {
            throw new DomainException("Security token is expired or already used.");
        }

        ConsumedAtUtc = now;
    }
}
