using System.Net;
using FoodCommerce.Domain.Identity;
using FoodCommerce.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FoodCommerce.IntegrationTests.Auth;

[Collection(DatabaseCollection.Name)]
public sealed class SessionTests(SqlServerFixture database)
{
    private readonly ApiFactory _api = database.GetApi("auth");

    [Fact]
    public async Task Protected_endpoint_requires_a_valid_access_token()
    {
        var client = _api.CreateApiClient();
        var user = TestUser.Random();
        var session = await client.RegisterAsync(user);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetWithTokenAsync("/api/v1/account/me", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetWithTokenAsync("/api/v1/account/me", session.AccessToken + "x")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetWithTokenAsync("/api/v1/account/me", "not.a.jwt")).StatusCode);

        var me = await client.GetWithTokenAsync("/api/v1/account/me", session.AccessToken);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.Equal(user.Email, (await me.ReadJsonAsync()).GetProperty("email").GetString());
    }

    [Fact]
    public async Task Token_signed_by_a_different_api_instance_is_rejected()
    {
        var other = database.GetApi("auth-other-key");
        var foreignSession = await other.CreateApiClient().RegisterAsync(TestUser.Random());

        var response = await _api.CreateApiClient().GetWithTokenAsync("/api/v1/account/me", foreignSession.AccessToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_rotates_the_refresh_token_and_issues_new_access_token()
    {
        var client = _api.CreateApiClient();
        var session = await client.RegisterAsync(TestUser.Random());

        var refreshed = await client.RefreshAsync(session.RefreshCookie);

        Assert.Equal(HttpStatusCode.OK, refreshed.Response.StatusCode);
        Assert.NotNull(refreshed.AccessToken);
        Assert.NotNull(refreshed.RefreshCookie);
        Assert.NotEqual(session.RefreshCookie, refreshed.RefreshCookie);
        Assert.Equal(HttpStatusCode.OK, (await client.GetWithTokenAsync("/api/v1/account/me", refreshed.AccessToken)).StatusCode);
    }

    [Fact]
    public async Task Reusing_a_rotated_refresh_token_revokes_the_whole_session_family()
    {
        var client = _api.CreateApiClient();
        var session = await client.RegisterAsync(TestUser.Random());
        var rotated = await client.RefreshAsync(session.RefreshCookie);

        // Attacker replays the stolen, already-rotated token.
        var replay = await client.RefreshAsync(session.RefreshCookie);
        Assert.Equal(HttpStatusCode.Unauthorized, replay.Response.StatusCode);

        // The legitimate holder's newer token is now revoked too.
        var legit = await client.RefreshAsync(rotated.RefreshCookie);
        Assert.Equal(HttpStatusCode.Unauthorized, legit.Response.StatusCode);

        await _api.WithDbAsync(async db =>
        {
            var userId = await db.Users.Where(u => u.Email == (string)session.User.GetProperty("email").GetString()!).Select(u => u.Id).SingleAsync();
            Assert.Contains(await db.RefreshTokens.Where(t => t.UserId == userId).ToListAsync(), t => t.RevocationReason == RefreshTokenRevocationReasons.ReuseDetected);
            Assert.DoesNotContain(await db.RefreshTokens.Where(t => t.UserId == userId).ToListAsync(), t => t.RevokedAtUtc == null);
        });
    }

    [Fact]
    public async Task Refresh_without_or_with_unknown_cookie_is_unauthorized_and_clears_cookie()
    {
        var client = _api.CreateApiClient();

        var missing = await client.RefreshAsync(null);
        var unknown = await client.RefreshAsync("bogus-token-value");

        Assert.Equal(HttpStatusCode.Unauthorized, missing.Response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.Response.StatusCode);
        Assert.Contains("expires=Thu, 01 Jan 1970", unknown.Response.GetSetCookie(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Logout_revokes_refresh_token_and_clears_cookie()
    {
        var client = _api.CreateApiClient();
        var session = await client.RegisterAsync(TestUser.Random());

        var logout = await client.LogoutAsync(session.RefreshCookie);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Contains("expires=Thu, 01 Jan 1970", logout.GetSetCookie(), StringComparison.Ordinal);
        Assert.Contains("expires=Thu, 01 Jan 1970", logout.GetSetCookie("jp_has_session"), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.RefreshAsync(session.RefreshCookie)).Response.StatusCode);

        // Idempotent: a second logout (or one without a cookie) still succeeds.
        Assert.Equal(HttpStatusCode.NoContent, (await client.LogoutAsync(session.RefreshCookie)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.LogoutAsync(null)).StatusCode);
    }

    [Fact]
    public async Task Logout_on_one_device_keeps_other_sessions_alive()
    {
        var phoneClient = _api.CreateApiClient();
        var laptopClient = _api.CreateApiClient();
        var user = TestUser.Random();
        var phone = await phoneClient.RegisterAsync(user);
        var laptop = await laptopClient.LoginAsync(user.Email, user.Password);

        await phoneClient.LogoutAsync(phone.RefreshCookie);

        Assert.Equal(HttpStatusCode.OK, (await laptopClient.RefreshAsync(laptop.RefreshCookie)).Response.StatusCode);
    }

    [Fact]
    public async Task Suspended_user_cannot_refresh()
    {
        var client = _api.CreateApiClient();
        var user = TestUser.Random();
        var session = await client.RegisterAsync(user);

        await _api.WithDbAsync(async db =>
        {
            var entity = await db.Users.SingleAsync(u => u.NormalizedEmail == user.NormalizedEmail);
            entity.Suspend();
            await db.SaveChangesAsync();
        });

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.RefreshAsync(session.RefreshCookie)).Response.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.LoginAsync(user.Email, user.Password)).Response.StatusCode);
    }

    [Fact]
    public async Task Admin_endpoint_enforces_role_based_access()
    {
        var client = _api.CreateApiClient();
        var user = TestUser.Random();
        var customer = await client.RegisterAsync(user);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetWithTokenAsync("/api/v1/admin/system/status", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetWithTokenAsync("/api/v1/admin/system/status", customer.AccessToken)).StatusCode);

        await _api.WithDbAsync(async db =>
        {
            var entity = await db.Users.Include(u => u.Roles).SingleAsync(u => u.NormalizedEmail == user.NormalizedEmail);
            entity.AssignRole(await db.Roles.SingleAsync(r => r.Id == Roles.AdminId), DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
        });

        // Roles are embedded in the access token, so a new token is needed after promotion.
        var admin = await client.LoginAsync(user.Email, user.Password);
        var status = await client.GetWithTokenAsync("/api/v1/admin/system/status", admin.AccessToken);
        Assert.Equal(HttpStatusCode.OK, status.StatusCode);
        Assert.Equal("Testing", (await status.ReadJsonAsync()).GetProperty("environment").GetString());
    }

    [Fact]
    public async Task Health_endpoints_report_database_readiness()
    {
        var client = _api.CreateApiClient();
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/live")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health/ready")).StatusCode);
    }

    [Fact]
    public async Task Unknown_api_version_is_never_served()
    {
        // Anonymous callers hit the secure-by-default fallback policy (401) before version negotiation (400).
        var response = await _api.CreateApiClient().PostAsync("/api/v9/auth/login", null);
        Assert.True(response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized, response.StatusCode.ToString());
    }
}
