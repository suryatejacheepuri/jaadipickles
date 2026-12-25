namespace FoodCommerce.Infrastructure.Catalog;

/// <summary>Committed storefront imagery served from the Angular <c>public/images/catalog</c> folder.</summary>
internal static class CatalogMedia
{
    public const string Fallback = "/images/catalog/fallback.jpg";
    public const string BrandStory = "/images/catalog/brand-story.jpg";

    public static string Category(string slug) => $"/images/catalog/categories/{slug}.jpg";

    public static string Product(string productSlug) => $"/images/catalog/products/{productSlug}.jpg";

    public static string HeroBanner(int order) => $"/images/catalog/banners/hero-{order}.jpg";

    public static string PromoBanner(int order) => $"/images/catalog/banners/promo-{order}.jpg";
}