namespace FoodCommerce.IntegrationTests.Infrastructure;

/// <summary>
/// Guest cart identity is stored in an httpOnly cookie; integration clients disable automatic
/// cookie handling so refresh-token tests stay isolated.
/// </summary>
internal static class GuestCartCookieExtensions
{
    public const string CookieName = "__Secure-jp_guest_cart";

    public static string? GetGuestCartCookieValue(this HttpResponseMessage response)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var values))
        {
            return null;
        }

        var setCookie = values.FirstOrDefault(v => v.StartsWith(CookieName + "=", StringComparison.Ordinal));
        if (setCookie is null)
        {
            return null;
        }

        var value = setCookie.Split(';')[0][(CookieName.Length + 1)..];
        return value.Length > 0 ? value : null;
    }

    public static void AttachGuestCartCookie(this HttpRequestMessage request, string? cookieValue)
    {
        if (string.IsNullOrEmpty(cookieValue))
        {
            return;
        }

        request.Headers.Add("Cookie", $"{CookieName}={cookieValue}");
    }

    public const string GuestCartHeaderName = "X-Jp-Guest-Cart";

    public static void AttachGuestCartHeader(this HttpRequestMessage request, Guid? guestId)
    {
        if (guestId is null)
        {
            return;
        }

        request.Headers.TryAddWithoutValidation(GuestCartHeaderName, guestId.Value.ToString("D"));
    }

    public static string? MergeGuestCartCookie(string? current, HttpResponseMessage response) =>
        response.GetGuestCartCookieValue() ?? current;
}