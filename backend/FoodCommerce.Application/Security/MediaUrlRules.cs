using FoodCommerce.Application.Media;

namespace FoodCommerce.Application.Security;

public static class MediaUrlRules
{
    public static bool IsAllowedCatalogMediaUrl(string? url, MediaOptions options, bool required)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return !required;
        }

        var trimmed = url.Trim();
        if (trimmed.StartsWith('/') && !trimmed.StartsWith("//", StringComparison.Ordinal))
        {
            return options.AllowedRelativePathPrefixes.Any(p => trimmed.StartsWith(p, StringComparison.OrdinalIgnoreCase));
        }

        if (!SafeHttpUrlRules.IsAllowedHttpUrl(trimmed, required: true))
        {
            return false;
        }

        var prefixes = options.AllowedPublicUrlPrefixes();
        if (prefixes.Count == 0)
        {
            return SafeHttpUrlRules.IsAllowedHttpUrl(trimmed, required: true);
        }

        return prefixes.Any(p => trimmed.StartsWith(p, StringComparison.OrdinalIgnoreCase));
    }
}