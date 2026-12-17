using Microsoft.Extensions.Options;

namespace FoodCommerce.Api.Auth;

public sealed class RefreshCookieOptions
{
    public const string SectionName = "Auth:RefreshCookie";

    /// <summary>The <c>__Secure-</c> prefix makes browsers reject the cookie unless it is Secure.</summary>
    public string Name { get; set; } = "__Secure-jp_refresh";

    /// <summary>Scoped to the auth endpoints so the token is never sent with ordinary API or page requests.</summary>
    public string Path { get; set; } = "/api/v1/auth";

    public string? Domain { get; set; }
}

/// <summary>Reads and writes the HttpOnly, Secure, SameSite=Strict refresh-token cookie.</summary>
public sealed class RefreshTokenCookie(IOptions<RefreshCookieOptions> options)
{
    private readonly RefreshCookieOptions _options = options.Value;

    public string? Read(HttpRequest request) => request.Cookies.TryGetValue(_options.Name, out var value) ? value : null;

    public void Write(HttpResponse response, string token, DateTimeOffset expiresAtUtc) =>
        response.Cookies.Append(_options.Name, token, Build(expiresAtUtc));

    public void Clear(HttpResponse response) =>
        response.Cookies.Delete(_options.Name, Build(DateTimeOffset.UnixEpoch));

    private CookieOptions Build(DateTimeOffset expires) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = _options.Path,
        Domain = _options.Domain,
        Expires = expires,
        IsEssential = true,
    };
}
