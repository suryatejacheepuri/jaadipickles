namespace FoodCommerce.Application.Media;

public static class CatalogBlobPathRules
{
    public static bool IsSafeCatalogBlobPath(string blobName, MediaOptions settings)
    {
        if (string.IsNullOrWhiteSpace(blobName)
            || blobName.Contains("..", StringComparison.Ordinal)
            || blobName.StartsWith('/'))
        {
            return false;
        }

        var normalized = blobName.Replace("\\", "/").TrimStart('/');
        var prefix = string.IsNullOrWhiteSpace(settings.ContentRootPath)
            ? "catalog/"
            : $"{settings.ContentRootPath.Trim('/')}/catalog/";

        return normalized.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
    }
}