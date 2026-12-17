using FoodCommerce.Domain.Common;
using FoodCommerce.Domain.Identity;

namespace FoodCommerce.UnitTests.Domain;

public sealed class RefreshTokenTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);
    private static readonly TimeSpan FamilyLifetime = TimeSpan.FromDays(30);

    private static RefreshToken Issue() =>
        RefreshToken.Issue(Guid.NewGuid(), "hash-1", Now, Lifetime, FamilyLifetime, "127.0.0.1", "test-agent");

    [Fact]
    public void Issued_token_is_active_until_expiry()
    {
        var token = Issue();

        Assert.True(token.IsActive(Now));
        Assert.Equal(Now.Add(Lifetime), token.ExpiresAtUtc);
        Assert.Equal(Now.Add(FamilyLifetime), token.FamilyExpiresAtUtc);
        Assert.False(token.IsActive(Now.Add(Lifetime)));
    }

    [Fact]
    public void Rotation_revokes_current_and_links_successor_in_same_family()
    {
        var token = Issue();
        var later = Now.AddDays(1);

        var successor = token.Rotate("hash-2", later, Lifetime, "10.0.0.1", "agent");

        Assert.True(token.IsRevoked);
        Assert.Equal(RefreshTokenRevocationReasons.Rotated, token.RevocationReason);
        Assert.Equal(successor.Id, token.ReplacedByTokenId);
        Assert.Equal(token.FamilyId, successor.FamilyId);
        Assert.Equal(token.UserId, successor.UserId);
        Assert.True(successor.IsActive(later));
        Assert.NotEqual(token.Id, successor.Id);
    }

    [Fact]
    public void Rotation_never_extends_beyond_family_lifetime()
    {
        var token = Issue();
        var nearFamilyEnd = Now.Add(FamilyLifetime).AddDays(-1);
        var current = token;

        // Keep the chain alive by rotating every 6 days up to the family end.
        for (var t = Now.AddDays(6); t < nearFamilyEnd; t = t.AddDays(6))
        {
            current = current.Rotate($"h{t.Ticks}", t, Lifetime, null, null);
        }

        var last = current.Rotate("final", nearFamilyEnd, Lifetime, null, null);
        Assert.Equal(token.FamilyExpiresAtUtc, last.ExpiresAtUtc);
        Assert.False(last.IsActive(token.FamilyExpiresAtUtc));
    }

    [Fact]
    public void Revoked_or_expired_tokens_cannot_be_rotated()
    {
        var revoked = Issue();
        revoked.Revoke(Now, null, RefreshTokenRevocationReasons.Logout);
        Assert.Throws<DomainException>(() => revoked.Rotate("x", Now, Lifetime, null, null));

        var expired = Issue();
        Assert.Throws<DomainException>(() => expired.Rotate("x", Now.Add(Lifetime), Lifetime, null, null));
    }

    [Fact]
    public void Revocation_is_idempotent_and_keeps_first_reason()
    {
        var token = Issue();
        token.Revoke(Now, "1.1.1.1", RefreshTokenRevocationReasons.Logout);
        token.Revoke(Now.AddMinutes(1), "2.2.2.2", RefreshTokenRevocationReasons.ReuseDetected);

        Assert.Equal(RefreshTokenRevocationReasons.Logout, token.RevocationReason);
        Assert.Equal("1.1.1.1", token.RevokedByIp);
    }

    [Fact]
    public void Sibling_can_only_be_issued_for_a_rotated_token()
    {
        var token = Issue();
        Assert.Throws<DomainException>(() => token.IssueSiblingAfterConcurrentRotation("s", Now, Lifetime, null, null));

        token.Rotate("hash-2", Now, Lifetime, null, null);
        var sibling = token.IssueSiblingAfterConcurrentRotation("hash-3", Now.AddSeconds(2), Lifetime, null, null);
        Assert.Equal(token.FamilyId, sibling.FamilyId);
        Assert.True(sibling.IsActive(Now.AddSeconds(2)));

        var loggedOut = Issue();
        loggedOut.Revoke(Now, null, RefreshTokenRevocationReasons.Logout);
        Assert.Throws<DomainException>(() => loggedOut.IssueSiblingAfterConcurrentRotation("s", Now, Lifetime, null, null));
    }

    [Fact]
    public void Long_user_agent_is_truncated()
    {
        var token = RefreshToken.Issue(Guid.NewGuid(), "h", Now, Lifetime, FamilyLifetime, null, new string('a', 2000));
        Assert.Equal(512, token.UserAgent!.Length);
    }

    [Fact]
    public void Security_token_is_single_use_and_expires()
    {
        var token = UserSecurityToken.Create(Guid.NewGuid(), SecurityTokenPurpose.PasswordReset, "h", Now, TimeSpan.FromHours(1));

        Assert.True(token.IsUsable(Now.AddMinutes(59)));
        Assert.False(token.IsUsable(Now.AddHours(1)));

        token.Consume(Now);
        Assert.False(token.IsUsable(Now));
        Assert.Throws<DomainException>(() => token.Consume(Now));
    }
}
