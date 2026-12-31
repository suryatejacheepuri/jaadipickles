namespace FoodCommerce.Application.Media;

public static class CatalogMediaUrls
{
    public static string BuildStorefrontProxyUrl(string apiBase, string blobName)
    {
        var encodedPath = string.Join(
            "/",
            blobName.TrimStart('/').Split('/', StringSplitOptions.RemoveEmptyEntries)
                .Select(Uri.EscapeDataString));
        var baseUrl = apiBase.TrimEnd('/');
        return $"{baseUrl}/storefront/catalog-media/{encodedPath}";
    }
}