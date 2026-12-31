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

    /// <summary>
    /// Non-secret, script-readable flag set alongside the refresh cookie so the SPA only attempts a
    /// silent refresh when a session may exist (avoids a 401 round trip for every anonymous visit).
    /// </summary>
    public string SessionHintName { get; set; } = "jp_has_session";

    public string SameSite { get; set; } = "Strict";
}

/// <summary>Reads and writes the HttpOnly, Secure refresh-token cookie.</summary>
public sealed class RefreshTokenCookie(IOptions<RefreshCookieOptions> options)
{
    private readonly RefreshCookieOptions _options = options.Value;

    public string? Read(HttpRequest request) => request.Cookies.TryGetValue(_options.Name, out var value) ? value : null;

    public void Write(HttpResponse response, string token, DateTimeOffset expiresAtUtc)
    {
        response.Cookies.Append(_options.Name, token, Build(expiresAtUtc));
        response.Cookies.Append(_options.SessionHintName, "1", BuildHint(expiresAtUtc));
    }

    public void Clear(HttpResponse response)
    {
        response.Cookies.Delete(_options.Name, Build(DateTimeOffset.UnixEpoch));
        response.Cookies.Delete(_options.SessionHintName, BuildHint(DateTimeOffset.UnixEpoch));
    }

    private CookieOptions Build(DateTimeOffset expires) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = ParseSameSite(_options.SameSite),
        Path = _options.Path,
        Domain = _options.Domain,
        Expires = expires,
        IsEssential = true,
    };

    private CookieOptions BuildHint(DateTimeOffset expires) => new()
    {
        HttpOnly = false,
        Secure = true,
        SameSite = ParseSameSite(_options.SameSite),
        Path = "/",
        Domain = _options.Domain,
        Expires = expires,
        IsEssential = true,
    };

    private static SameSiteMode ParseSameSite(string? value) =>
        value?.Trim().ToLowerInvariant() switch
        {
            "none" => SameSiteMode.None,
            "strict" => SameSiteMode.Strict,
            _ => SameSiteMode.Lax,
        };
}
