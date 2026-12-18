namespace FoodCommerce.Application.Security;

/// <summary>Validates admin-supplied HTTP(S) URLs to block active-content and unexpected schemes.</summary>
public static class SafeHttpUrlRules
{
    private static readonly HashSet<string> BlockedSchemes = new(StringComparer.OrdinalIgnoreCase)
    {
        "javascript",
        "data",
        "vbscript",
        "file",
    };

    public static bool IsAllowedHttpUrl(string? url, bool required)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return !required;
        }

        if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
        {
            return false;
        }

        if (BlockedSchemes.Contains(uri.Scheme))
        {
            return false;
        }

        return uri.Scheme is "https" or "http";
    }
}