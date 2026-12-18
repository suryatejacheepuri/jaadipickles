using FoodCommerce.Domain.Common;
using FoodCommerce.Domain.Identity;

namespace FoodCommerce.UnitTests.Domain;

public sealed class UserTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 10, 0, 0, TimeSpan.Zero);

    private static User NewUser() => User.Register("  Asha Rao ", "  Asha.Rao@Example.COM ", "+919876543210", "hash", Now);

    [Fact]
    public void Register_trims_and_normalises_identity_fields()
    {
        var user = NewUser();

        Assert.Equal("Asha Rao", user.FullName);
        Assert.Equal("Asha.Rao@Example.COM", user.Email);
        Assert.Equal("asha.rao@example.com", user.NormalizedEmail);
        Assert.Equal(UserStatus.Active, user.Status);
        Assert.False(user.EmailConfirmed);
        Assert.False(string.IsNullOrEmpty(user.SecurityStamp));
    }

    [Theory]
    [InlineData("", "a@b.com", "+919876543210", "hash")]
    [InlineData("Asha", "", "+919876543210", "hash")]
    [InlineData("Asha", "a@b.com", "9876543210", "hash")]
    [InlineData("Asha", "a@b.com", "+919876543210", "")]
    public void Register_rejects_invalid_input(string name, string email, string mobile, string hash) =>
        Assert.Throws<DomainException>(() => User.Register(name, email, mobile, hash, Now));

    [Fact]
    public void Failed_sign_ins_lock_the_account_at_the_threshold()
    {
        var user = NewUser();

        for (var i = 0; i < 4; i++)
        {
            Assert.False(user.RecordFailedSignIn(Now, maxFailedAttempts: 5, TimeSpan.FromMinutes(15), TimeSpan.FromHours(2)));
        }

        Assert.False(user.IsLockedOut(Now));
        Assert.True(user.RecordFailedSignIn(Now, 5, TimeSpan.FromMinutes(15), TimeSpan.FromHours(2)));
        Assert.True(user.IsLockedOut(Now.AddMinutes(14)));
        Assert.False(user.IsLockedOut(Now.AddMinutes(15)));
    }

    [Fact]
    public void Lockout_window_restarts_after_it_elapses()
    {
        var user = NewUser();
        for (var i = 0; i < 3; i++)
        {
            user.RecordFailedSignIn(Now, 3, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(30));
        }

        var later = Now.AddMinutes(2);
        Assert.False(user.IsLockedOut(later));
        Assert.False(user.RecordFailedSignIn(later, 3, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(30)));
        Assert.Equal(1, user.AccessFailedCount);
    }

    [Fact]
    public void Successful_sign_in_clears_failures_and_records_time()
    {
        var user = NewUser();
        user.RecordFailedSignIn(Now, 5, TimeSpan.FromMinutes(15), TimeSpan.FromHours(2));

        user.RecordSuccessfulSignIn(Now);

        Assert.Equal(0, user.AccessFailedCount);
        Assert.Null(user.LockoutEndUtc);
        Assert.Equal(Now, user.LastLoginAtUtc);
    }

    [Fact]
    public void Changing_password_rotates_security_stamp_and_clears_lockout()
    {
        var user = NewUser();
        var stamp = user.SecurityStamp;
        for (var i = 0; i < 5; i++)
        {
            user.RecordFailedSignIn(Now, 5, TimeSpan.FromMinutes(15), TimeSpan.FromHours(2));
        }

        user.ChangePasswordHash("new-hash", Now.AddMinutes(1));

        Assert.Equal("new-hash", user.PasswordHash);
        Assert.NotEqual(stamp, user.SecurityStamp);
        Assert.False(user.IsLockedOut(Now.AddMinutes(1)));
    }

    [Fact]
    public void Upgrading_hash_keeps_security_stamp()
    {
        var user = NewUser();
        var stamp = user.SecurityStamp;

        user.UpgradePasswordHash("stronger-hash");

        Assert.Equal(stamp, user.SecurityStamp);
    }

    [Fact]
    public void Suspended_users_cannot_sign_in()
    {
        var user = NewUser();
        user.Suspend();
        Assert.False(user.CanSignIn);
        user.Reactivate();
        Assert.True(user.CanSignIn);
    }
}
