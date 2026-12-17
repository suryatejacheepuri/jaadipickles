using System.Net;
using System.Net.Http.Json;
using FoodCommerce.Domain.Platform;
using FoodCommerce.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace FoodCommerce.IntegrationTests.Auth;

[Collection(DatabaseCollection.Name)]
public sealed class RegistrationAndLoginTests(SqlServerFixture database)
{
    private readonly ApiFactory _api = database.GetApi("auth");

    [Fact]
    public async Task Register_creates_customer_with_hashed_password_and_secure_refresh_cookie()
    {
        var client = _api.CreateApiClient();
        var user = TestUser.Random();

        var result = await client.RegisterAsync(user);

        Assert.Equal(HttpStatusCode.Created, result.Response.StatusCode);
        Assert.False(string.IsNullOrEmpty(result.AccessToken));
        Assert.Equal(user.Email, result.User.GetProperty("email").GetString());
        Assert.Equal("+91" + user.Mobile, result.User.GetProperty("mobileNumber").GetString());
        Assert.False(result.User.GetProperty("emailVerified").GetBoolean());
        Assert.Equal("Customer", result.User.GetProperty("roles")[0].GetString());

        var body = await result.Response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("refreshToken", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("passwordHash", body, StringComparison.OrdinalIgnoreCase);

        var cookie = result.Response.GetSetCookie()!.ToLowerInvariant();
        Assert.Contains("httponly", cookie, StringComparison.Ordinal);
        Assert.Contains("secure", cookie, StringComparison.Ordinal);
        Assert.Contains("samesite=strict", cookie, StringComparison.Ordinal);
        Assert.Contains("path=/api/v1/auth", cookie, StringComparison.Ordinal);
        Assert.Equal("no-store", result.Response.Headers.CacheControl?.ToString());

        var hint = result.Response.GetSetCookie("jp_has_session")!.ToLowerInvariant();
        Assert.StartsWith("jp_has_session=1;", hint, StringComparison.Ordinal);
        Assert.DoesNotContain("httponly", hint, StringComparison.Ordinal);
        Assert.Contains("secure", hint, StringComparison.Ordinal);
        Assert.Contains("path=/;", hint + ";", StringComparison.Ordinal);

        await _api.WithDbAsync(async db =>
        {
            var stored = await db.Users.SingleAsync(u => u.NormalizedEmail == user.NormalizedEmail);
            Assert.NotEqual(user.Password, stored.PasswordHash);
            Assert.DoesNotContain(user.Password, stored.PasswordHash, StringComparison.Ordinal);
            Assert.StartsWith("AQAAAA", stored.PasswordHash, StringComparison.Ordinal);

            var refresh = await db.RefreshTokens.SingleAsync(t => t.UserId == stored.Id);
            Assert.NotEqual(result.RefreshCookie, refresh.TokenHash);
            Assert.Equal(64, refresh.TokenHash.Length);

            Assert.True(await db.AuditLogs.AnyAsync(a => a.UserId == stored.Id && a.Action == AuditActions.UserRegistered));
        });

        Assert.Contains(_api.Emails.Sent, e => e.To == user.Email && e.Kind == "verify");
    }

    [Fact]
    public async Task Register_rejects_duplicate_email_case_insensitively()
    {
        var client = _api.CreateApiClient();
        var user = TestUser.Random();
        await client.RegisterAsync(user);

        var duplicate = TestUser.Random() with { Email = user.Email.ToUpperInvariant() };
        var result = await client.RegisterAsync(duplicate);

        Assert.Equal(HttpStatusCode.Conflict, result.Response.StatusCode);
        var problem = await result.Response.ReadJsonAsync();
        Assert.Equal("auth.email_taken", problem.GetProperty("code").GetString());
        Assert.True(problem.GetProperty("errors").TryGetProperty("email", out _));
        Assert.Null(result.Response.GetSetCookie());
    }

    [Fact]
    public async Task Register_rejects_duplicate_mobile_in_any_format()
    {
        var client = _api.CreateApiClient();
        var user = TestUser.Random();
        await client.RegisterAsync(user);

        var duplicate = TestUser.Random() with { Mobile = $"+91 {user.Mobile[..5]} {user.Mobile[5..]}" };
        var result = await client.RegisterAsync(duplicate);

        Assert.Equal(HttpStatusCode.Conflict, result.Response.StatusCode);
        var problem = await result.Response.ReadJsonAsync();
        Assert.Equal("auth.mobile_taken", problem.GetProperty("code").GetString());
        Assert.True(problem.GetProperty("errors").TryGetProperty("mobileNumber", out _));
    }

    [Fact]
    public async Task Register_validates_every_field_server_side()
    {
        var client = _api.CreateApiClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            fullName = "",
            email = "not-an-email",
            mobileNumber = "12345",
            password = "weak",
            confirmPassword = "different",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var errors = (await response.ReadJsonAsync()).GetProperty("errors");
        foreach (var field in new[] { "fullName", "email", "mobileNumber", "password", "confirmPassword" })
        {
            Assert.True(errors.TryGetProperty(field, out _), $"missing error for {field}");
        }
    }

    [Fact]
    public async Task Register_ignores_mass_assigned_fields()
    {
        var client = _api.CreateApiClient();
        var user = TestUser.Random();

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", new
        {
            fullName = user.FullName,
            email = user.Email,
            mobileNumber = user.Mobile,
            password = user.Password,
            confirmPassword = user.Password,
            roles = new[] { "Admin" },
            emailConfirmed = true,
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var json = await response.ReadJsonAsync();
        Assert.Equal(["Customer"], json.GetProperty("user").GetProperty("roles").EnumerateArray().Select(r => r.GetString()));
        Assert.False(json.GetProperty("user").GetProperty("emailVerified").GetBoolean());
    }

    [Fact]
    public async Task Auth_endpoints_require_anti_forgery_header()
    {
        var client = _api.CreateClient(new() { BaseAddress = new Uri("https://localhost") });

        var response = await client.PostAsJsonAsync("/api/v1/auth/register", TestUser.Random().RegisterBody());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("security.csrf_header_missing", (await response.ReadJsonAsync()).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Login_succeeds_with_correct_credentials_and_any_email_casing()
    {
        var client = _api.CreateApiClient();
        var user = TestUser.Random();
        await client.RegisterAsync(user);

        var result = await client.LoginAsync("  " + user.Email.ToUpperInvariant() + " ", user.Password);

        Assert.Equal(HttpStatusCode.OK, result.Response.StatusCode);
        Assert.NotNull(result.AccessToken);
        Assert.NotNull(result.RefreshCookie);
    }

    [Fact]
    public async Task Login_failures_are_generic_for_wrong_password_and_unknown_account()
    {
        var client = _api.CreateApiClient();
        var user = TestUser.Random();
        await client.RegisterAsync(user);

        var wrongPassword = await client.LoginAsync(user.Email, "Wrong&Password1");
        var unknown = await client.LoginAsync("nobody." + Guid.NewGuid().ToString("N") + "@example.com", "Wrong&Password1");

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.Response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.Response.StatusCode);
        var a = await wrongPassword.Response.ReadJsonAsync();
        var b = await unknown.Response.ReadJsonAsync();
        Assert.Equal(a.GetProperty("title").GetString(), b.GetProperty("title").GetString());
        Assert.Equal("auth.invalid_credentials", a.GetProperty("code").GetString());
        Assert.Null(wrongPassword.Response.GetSetCookie());
    }

    [Fact]
    public async Task Account_is_locked_after_five_failed_attempts_even_for_correct_password()
    {
        var client = _api.CreateApiClient();
        var user = TestUser.Random();
        await client.RegisterAsync(user);

        for (var i = 0; i < 4; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.LoginAsync(user.Email, "Wrong&Password1")).Response.StatusCode);
        }

        var fifth = await client.LoginAsync(user.Email, "Wrong&Password1");
        Assert.Equal(HttpStatusCode.Locked, fifth.Response.StatusCode);
        Assert.Equal("auth.account_locked", (await fifth.Response.ReadJsonAsync()).GetProperty("code").GetString());

        var correct = await client.LoginAsync(user.Email, user.Password);
        Assert.Equal(HttpStatusCode.Locked, correct.Response.StatusCode);
        Assert.Null(correct.AccessToken);

        await _api.WithDbAsync(async db =>
            Assert.True(await db.AuditLogs.AnyAsync(a => a.Action == AuditActions.AccountLockedOut && a.EntityId != null)));
    }

    [Fact]
    public async Task Successful_login_resets_failed_attempt_counter()
    {
        var client = _api.CreateApiClient();
        var user = TestUser.Random();
        await client.RegisterAsync(user);

        for (var i = 0; i < 4; i++)
        {
            await client.LoginAsync(user.Email, "Wrong&Password1");
        }

        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync(user.Email, user.Password)).Response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.LoginAsync(user.Email, "Wrong&Password1")).Response.StatusCode);
    }

    [Fact]
    public async Task Concurrent_registrations_with_same_email_create_exactly_one_account()
    {
        var user = TestUser.Random();
        var attempts = Enumerable.Range(0, 5).Select(i =>
            _api.CreateApiClient().RegisterAsync(TestUser.Random() with { Email = user.Email }));

        var results = await Task.WhenAll(attempts);

        Assert.Equal(1, results.Count(r => r.Response.StatusCode == HttpStatusCode.Created));
        Assert.All(results.Where(r => r.Response.StatusCode != HttpStatusCode.Created), r => Assert.Equal(HttpStatusCode.Conflict, r.Response.StatusCode));
    }
}
