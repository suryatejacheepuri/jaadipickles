using FoodCommerce.Application.Media;

namespace FoodCommerce.Application.Security;

public static class MediaUrlRules
{
    private const string ProxyPathSegment = "/storefront/catalog-media/";

    public static bool TryGetCatalogBlobName(string? url, MediaOptions options, out string blobName)
    {
        blobName = string.Empty;
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        var trimmed = url.Trim();
        var proxyAt = trimmed.IndexOf(ProxyPathSegment, StringComparison.OrdinalIgnoreCase);
        if (proxyAt >= 0)
        {
            var pathPart = trimmed[(proxyAt + ProxyPathSegment.Length)..];
            var cut = pathPart.IndexOfAny(['?', '#']);
            if (cut >= 0)
            {
                pathPart = pathPart[..cut];
            }

            blobName = Uri.UnescapeDataString(pathPart.Replace('\\', '/').TrimStart('/'));
            if (!CatalogBlobPathRules.IsSafeCatalogBlobPath(blobName, options))
            {
                return false;
            }

            blobName = CatalogBlobPathRules.NormalizeCatalogBlobName(blobName, options);
            return true;
        }

        if (!trimmed.Contains("://", StringComparison.Ordinal) && !trimmed.StartsWith('/'))
        {
            blobName = trimmed.Replace('\\', '/').TrimStart('/');
            if (!CatalogBlobPathRules.IsSafeCatalogBlobPath(blobName, options))
            {
                return false;
            }

            blobName = CatalogBlobPathRules.NormalizeCatalogBlobName(blobName, options);
            return true;
        }

        if (trimmed.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
            || trimmed.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            if (!SafeHttpUrlRules.IsAllowedHttpUrl(trimmed, required: true))
            {
                return false;
            }

            try
            {
                var path = new Uri(trimmed).AbsolutePath;
                var catalogSlash = path.IndexOf("/catalog/", StringComparison.OrdinalIgnoreCase);
                if (catalogSlash < 0)
                {
                    return false;
                }

                var start = catalogSlash + 1;
                if (catalogSlash > 0)
                {
                    var prevSlash = path.LastIndexOf('/', catalogSlash - 1);
                    if (prevSlash >= 0)
                    {
                        var folder = path[(prevSlash + 1)..catalogSlash];
                        if (!folder.Equals("catalog", StringComparison.OrdinalIgnoreCase))
                        {
                            start = prevSlash + 1;
                        }
                    }
                }

                blobName = Uri.UnescapeDataString(path[start..].TrimStart('/'));
                if (!CatalogBlobPathRules.IsSafeCatalogBlobPath(blobName, options))
                {
                    return false;
                }

                blobName = CatalogBlobPathRules.NormalizeCatalogBlobName(blobName, options);
                return true;
            }
            catch (UriFormatException)
            {
                return false;
            }
        }

        return false;
    }

    public static bool IsAllowedCatalogMediaUrl(string? url, MediaOptions options, bool required)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return !required;
        }

        var trimmed = url.Trim();
        if (TryGetCatalogBlobName(trimmed, options, out _))
        {
            return true;
        }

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