using Microsoft.Extensions.Options;

namespace FoodCommerce.Api.Auth;

public sealed class GuestCartCookieOptions
{
    public const string SectionName = "Commerce:GuestCartCookie";

    public string Name { get; set; } = "__Secure-jp_guest_cart";

    /// <summary>Lax for same-site API; None when the SPA calls the API on another origin (requires Secure).</summary>
    public string SameSite { get; set; } = "Lax";
}

/// <summary>HttpOnly guest cart identifier persisted for anonymous shoppers.</summary>
public sealed class GuestCartCookie(IOptions<GuestCartCookieOptions> options)
{
    private readonly GuestCartCookieOptions _options = options.Value;

    public Guid? Read(HttpRequest request) =>
        request.Cookies.TryGetValue(_options.Name, out var value) && Guid.TryParse(value, out var id) ? id : null;

    public void Write(HttpResponse response, Guid guestId, DateTimeOffset expiresAtUtc) =>
        response.Cookies.Append(_options.Name, guestId.ToString("D"), new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = ParseSameSite(_options.SameSite),
            Path = "/",
            Expires = expiresAtUtc,
            IsEssential = true,
        });

    private static SameSiteMode ParseSameSite(string? value) =>
        value?.Trim().ToLowerInvariant() switch
        {
            "none" => SameSiteMode.None,
            "strict" => SameSiteMode.Strict,
            _ => SameSiteMode.Lax,
        };

    public void Clear(HttpResponse response) =>
        response.Cookies.Delete(_options.Name, new CookieOptions
        {
            Path = "/",
            Secure = true,
            SameSite = ParseSameSite(_options.SameSite),
        });
}