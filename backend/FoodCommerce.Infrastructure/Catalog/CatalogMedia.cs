namespace FoodCommerce.Infrastructure.Catalog;

/// <summary>Committed storefront imagery served from the Angular <c>public/images/catalog</c> folder.</summary>
internal static class CatalogMedia
{
    public const string Fallback = "/images/catalog/fallback.jpg";
    public const string BrandStory = "/images/catalog/brand-story.jpg";

    public static string Category(string slug) => $"/images/catalog/categories/{slug}.jpg";

    public static string Product(string productSlug) => $"/images/catalog/products/{ProductArt(productSlug)}.jpg";

    public static string HeroBanner(int order) => $"/images/catalog/banners/hero-{order}.jpg";

    public static string PromoBanner(int order) => $"/images/catalog/banners/promo-{order}.jpg";

    private static string ProductArt(string slug) => slug switch
    {
        _ when slug.Contains("pickle", StringComparison.OrdinalIgnoreCase) => "pickles",
        _ when slug.Contains("podi", StringComparison.OrdinalIgnoreCase)
            || slug.Contains("powder", StringComparison.OrdinalIgnoreCase) => "podis",
        _ when slug.Contains("murukku", StringComparison.OrdinalIgnoreCase)
            || slug.Contains("pakoda", StringComparison.OrdinalIgnoreCase)
            || slug.Contains("boondi", StringComparison.OrdinalIgnoreCase)
            || slug.Contains("mixture", StringComparison.OrdinalIgnoreCase) => "snacks",
        _ when slug.Contains("laddu", StringComparison.OrdinalIgnoreCase)
            || slug.Contains("burfi", StringComparison.OrdinalIgnoreCase)
            || slug.Contains("halwa", StringComparison.OrdinalIgnoreCase) => "sweets",
        _ when slug.Contains("papad", StringComparison.OrdinalIgnoreCase)
            || slug.Contains("pulihora", StringComparison.OrdinalIgnoreCase)
            || slug.Contains("rice", StringComparison.OrdinalIgnoreCase) => "traditional",
        _ => "pickles",
    };
}