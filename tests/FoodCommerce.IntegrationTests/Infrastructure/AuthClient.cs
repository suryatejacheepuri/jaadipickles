using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace FoodCommerce.IntegrationTests.Infrastructure;

public sealed record TestUser(string FullName, string Email, string Mobile, string Password)
{
    public static TestUser Random(string password = "Mango&Chilli2026")
    {
        var id = Guid.NewGuid().ToString("N")[..10];
        var mobile = "9" + System.Security.Cryptography.RandomNumberGenerator.GetInt32(100_000_000, 999_999_999).ToString(System.Globalization.CultureInfo.InvariantCulture);
        return new TestUser("Test Customer", $"user.{id}@example.com", mobile, password);
    }

    public string NormalizedEmail => Email.Trim().ToLowerInvariant();

    public object RegisterBody() => new
    {
        fullName = FullName,
        email = Email,
        mobileNumber = Mobile,
        password = Password,
        confirmPassword = Password,
    };
}

public sealed record AuthResult(HttpResponseMessage Response, string? AccessToken, string? RefreshCookie)
{
    public JsonElement User => JsonDocument.Parse(Response.Content.ReadAsStringAsync().GetAwaiter().GetResult()).RootElement.GetProperty("user");
}

public static class AuthClientExtensions
{
    public const string RefreshCookieName = "__Secure-jp_refresh";

    public const string GuestCartCookieName = "__Secure-jp_guest_cart";

    public static async Task<AuthResult> RegisterAsync(this HttpClient client, TestUser user) =>
        await ToAuthResultAsync(await client.PostAsJsonAsync("/api/v1/auth/register", user.RegisterBody()));

    public static async Task<AuthResult> LoginAsync(this HttpClient client, string email, string password) =>
        await ToAuthResultAsync(await client.PostAsJsonAsync("/api/v1/auth/login", new { email, password }));

    public static async Task<AuthResult> RefreshAsync(this HttpClient client, string? refreshCookie)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        if (refreshCookie is not null)
        {
            request.Headers.Add("Cookie", $"{RefreshCookieName}={refreshCookie}");
        }

        return await ToAuthResultAsync(await client.SendAsync(request));
    }

    public static async Task<HttpResponseMessage> LogoutAsync(this HttpClient client, string? refreshCookie)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/logout");
        if (refreshCookie is not null)
        {
            request.Headers.Add("Cookie", $"{RefreshCookieName}={refreshCookie}");
        }

        return await client.SendAsync(request);
    }

    public static async Task<HttpResponseMessage> GetWithTokenAsync(this HttpClient client, string url, string? accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return await client.SendAsync(request);
    }

    public static string? GetSetCookie(this HttpResponseMessage response, string name = RefreshCookieName) =>
        response.Headers.TryGetValues("Set-Cookie", out var values)
            ? values.FirstOrDefault(v => v.StartsWith(name + "=", StringComparison.Ordinal))
            : null;

    public static string? GuestCartCookieHeader(this HttpResponseMessage response)
    {
        var setCookie = response.GetSetCookie(GuestCartCookieName);
        return setCookie?.Split(';')[0];
    }

    public static void WithGuestCartCookie(this HttpRequestMessage request, string? cookieHeader)
    {
        if (string.IsNullOrEmpty(cookieHeader))
        {
            return;
        }

        request.Headers.Add("Cookie", cookieHeader);
    }

    public static async Task<JsonElement> ReadJsonAsync(this HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

    private static async Task<AuthResult> ToAuthResultAsync(HttpResponseMessage response)
    {
        string? accessToken = null;
        if (response.IsSuccessStatusCode)
        {
            var json = await response.ReadJsonAsync();
            accessToken = json.GetProperty("accessToken").GetString();
        }

        var setCookie = response.GetSetCookie();
        string? cookieValue = null;
        if (setCookie is not null)
        {
            var value = setCookie.Split(';')[0][(RefreshCookieName.Length + 1)..];
            cookieValue = value.Length > 0 ? value : null;
        }

        return new AuthResult(response, accessToken, cookieValue);
    }
}
