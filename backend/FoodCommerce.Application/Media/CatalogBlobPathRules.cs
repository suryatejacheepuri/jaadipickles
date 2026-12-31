namespace FoodCommerce.Application.Media;

public static class CatalogBlobPathRules
{
    public static string NormalizeCatalogBlobName(string blobName, MediaOptions settings)
    {
        var normalized = blobName.Replace("\\", "/").TrimStart('/');
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return normalized;
        }

        var prefix = RequiredPrefix(settings);
        if (normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return normalized;
        }

        if (!string.IsNullOrWhiteSpace(settings.ContentRootPath)
            && normalized.StartsWith("catalog/", StringComparison.OrdinalIgnoreCase))
        {
            return $"{settings.ContentRootPath.Trim('/')}/{normalized}";
        }

        return normalized;
    }

    public static bool IsSafeCatalogBlobPath(string blobName, MediaOptions settings)
    {
        if (string.IsNullOrWhiteSpace(blobName)
            || blobName.Contains("..", StringComparison.Ordinal)
            || blobName.StartsWith('/'))
        {
            return false;
        }

        var normalized = NormalizeCatalogBlobName(blobName, settings);
        var prefix = RequiredPrefix(settings);
        return normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }

    private static string RequiredPrefix(MediaOptions settings) =>
        string.IsNullOrWhiteSpace(settings.ContentRootPath)
            ? "catalog/"
            : $"{settings.ContentRootPath.Trim('/')}/catalog/";
}