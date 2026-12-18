using Microsoft.Extensions.Caching.Memory;

namespace FoodCommerce.Infrastructure.Catalog;

internal static class CatalogCacheKeys
{
    public const string Navigation = "catalog:navigation";
    public const string Homepage = "catalog:homepage";
}

internal sealed class CatalogCacheInvalidator(IMemoryCache cache)
{
    public void InvalidateStorefront() => cache.Remove(CatalogCacheKeys.Navigation);
    public void InvalidateHomepage() => cache.Remove(CatalogCacheKeys.Homepage);

    public void InvalidateAll()
    {
        InvalidateStorefront();
        InvalidateHomepage();
    }
}