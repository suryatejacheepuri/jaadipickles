using System.Net;
using System.Net.Http.Json;
using FoodCommerce.IntegrationTests.Infrastructure;

namespace FoodCommerce.IntegrationTests.Auth;

[Collection(DatabaseCollection.Name)]
public sealed class RecoveryAndProtectionTests(SqlServerFixture database)
{
    private const string NewPassword = "Tamarind&Jaggery2027";
    private readonly ApiFactory _api = database.GetApi("auth");

    [Fact]
    public async Task Email_verification_link_confirms_email_once()
    {
        var client = _api.CreateApiClient();
        var user = TestUser.Random();
        var session = await client.RegisterAsync(user);
        var email = _api.Emails.Last(user.Email, "verify");
        Assert.Equal("https://shop.test/auth/verify-email", email.Link.GetLeftPart(UriPartial.Path));

        var verify = await client.PostAsJsonAsync("/api/v1/auth/verify-email", new { token = email.Token });
        Assert.Equal(HttpStatusCode.NoContent, verify.StatusCode);

        var me = await (await client.GetWithTokenAsync("/api/v1/account/me", session.AccessToken)).ReadJsonAsync();
        Assert.True(me.GetProperty("emailVerified").GetBoolean());

        var reuse = await client.PostAsJsonAsync("/api/v1/auth/verify-email", new { token = email.Token });
        Assert.Equal(HttpStatusCode.BadRequest, reuse.StatusCode);
        Assert.Equal("auth.invalid_or_expired_token", (await reuse.ReadJsonAsync()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Resend_verification_requires_authentication()
    {
        var client = _api.CreateApiClient();
        var user = TestUser.Random();
        var session = await client.RegisterAsync(user);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/v1/auth/resend-verification", null)).StatusCode);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/resend-verification");
        request.Headers.Authorization = new("Bearer", session.AccessToken);
        Assert.Equal(HttpStatusCode.Accepted, (await client.SendAsync(request)).StatusCode);
        Assert.Equal(2, _api.Emails.Sent.Count(e => e.To == user.Email && e.Kind == "verify"));
    }

    [Fact]
    public async Task Forgot_password_does_not_reveal_whether_account_exists()
    {
        var client = _api.CreateApiClient();
        var user = TestUser.Random();
        await client.RegisterAsync(user);

        var known = await client.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email = user.Email });
        var unknown = await client.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email = $"ghost.{Guid.NewGuid():N}@example.com" });

        Assert.Equal(HttpStatusCode.Accepted, known.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, unknown.StatusCode);
        Assert.Equal(await known.Content.ReadAsStringAsync(), await unknown.Content.ReadAsStringAsync());
        Assert.Single(_api.Emails.Sent, e => e.To == user.Email && e.Kind == "reset");
    }

    [Fact]
    public async Task Password_reset_changes_password_revokes_sessions_and_is_single_use()
    {
        var client = _api.CreateApiClient();
        var user = TestUser.Random();
        var session = await client.RegisterAsync(user);
        await client.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email = user.Email });
        var token = _api.Emails.Last(user.Email, "reset").Token;

        var weak = await client.PostAsJsonAsync("/api/v1/auth/reset-password", new { token, password = "weak", confirmPassword = "weak" });
        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);

        var reset = await client.PostAsJsonAsync("/api/v1/auth/reset-password", new { token, password = NewPassword, confirmPassword = NewPassword });
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.LoginAsync(user.Email, user.Password)).Response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync(user.Email, NewPassword)).Response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.RefreshAsync(session.RefreshCookie)).Response.StatusCode);

        var reuse = await client.PostAsJsonAsync("/api/v1/auth/reset-password", new { token, password = "Another&Pass2028", confirmPassword = "Another&Pass2028" });
        Assert.Equal(HttpStatusCode.BadRequest, reuse.StatusCode);
    }

    [Fact]
    public async Task Password_reset_rejects_forged_token()
    {
        var response = await _api.CreateApiClient().PostAsJsonAsync(
            "/api/v1/auth/reset-password",
            new { token = "forged-token", password = NewPassword, confirmPassword = NewPassword });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_endpoint_is_rate_limited_per_client()
    {
        var api = database.GetApi("auth-rate-limited", new Dictionary<string, string?>
        {
            ["RateLimiting:Login:PermitLimit"] = "3",
            ["RateLimiting:Login:Window"] = "00:05:00",
        });
        var client = api.CreateApiClient();

        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.LoginAsync("rate@example.com", "Wrong&Password1")).Response.StatusCode);
        }

        var limited = await client.LoginAsync("rate@example.com", "Wrong&Password1");
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.Response.StatusCode);
        Assert.True(limited.Response.Headers.RetryAfter is not null);
        Assert.Equal("rate_limited", (await limited.Response.ReadJsonAsync()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Concurrent_refresh_within_grace_period_does_not_terminate_session()
    {
        var api = database.GetApi("auth-grace", new Dictionary<string, string?>
        {
            ["Auth:RefreshTokenReuseGracePeriod"] = "00:00:30",
        });
        var client = api.CreateApiClient();
        var session = await client.RegisterAsync(TestUser.Random());

        // Two tabs refresh with the same cookie at (nearly) the same time.
        var first = await client.RefreshAsync(session.RefreshCookie);
        var second = await client.RefreshAsync(session.RefreshCookie);

        Assert.Equal(HttpStatusCode.OK, first.Response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.Response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.RefreshAsync(second.RefreshCookie)).Response.StatusCode);
    }

    [Fact]
    public async Task Security_headers_are_present_on_api_responses()
    {
        var response = await _api.CreateApiClient().GetAsync("/health/live");

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.True(response.Headers.Contains("X-Correlation-ID"));
    }
}
