namespace FoodCommerce.Api.Auth;

/// <summary>Fallback guest cart id when third-party cookies are blocked (e.g. iOS Safari cross-origin).</summary>
public static class GuestCartHeader
{
    public const string Name = "X-Jp-Guest-Cart";

    public static Guid? Read(HttpRequest request)
    {
        if (!request.Headers.TryGetValue(Name, out var values))
        {
            return null;
        }

        var raw = values.FirstOrDefault();
        return Guid.TryParse(raw, out var id) ? id : null;
    }
}