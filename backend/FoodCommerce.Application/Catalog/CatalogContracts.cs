namespace FoodCommerce.Application.Catalog;

public sealed record NavigationCategoryDto(
    Guid Id,
    string Name,
    string Slug,
    string? ImageUrl,
    IReadOnlyList<NavigationCategoryDto> Children);

public sealed record BannerDto(
    Guid Id,
    string Title,
    string? Subtitle,
    string? CallToActionText,
    string? LinkUrl,
    string DesktopImageUrl,
    string? MobileImageUrl,
    string AltText);

public sealed record FeaturedCategoryDto(
    Guid Id,
    string Name,
    string Slug,
    string? ImageUrl,
    string? Description);

public sealed record ProductCardDto(
    Guid Id,
    string Name,
    string Slug,
    string? ShortDescription,
    string CategoryName,
    string CategorySlug,
    string? ImageUrl,
    string? AltText,
    decimal Price,
    decimal? CompareAtPrice,
    string Currency,
    bool InStock,
    bool IsBestseller,
    bool IsNewArrival,
    bool IsFeatured);

public sealed record BrandStoryDto(
    string Eyebrow,
    string Heading,
    string Body,
    string? ImageUrl,
    string ImageAlt);

public sealed record TestimonialDto(string Quote, string Author, string? Location);

public sealed record HomepageDto(
    IReadOnlyList<BannerDto> HeroBanners,
    IReadOnlyList<BannerDto> PromoBanners,
    IReadOnlyList<FeaturedCategoryDto> FeaturedCategories,
    IReadOnlyList<ProductCardDto> Bestsellers,
    IReadOnlyList<ProductCardDto> NewArrivals,
    IReadOnlyList<ProductCardDto> Trending,
    IReadOnlyList<ProductCardDto> Recommended,
    IReadOnlyList<ProductCardDto> SpecialOffers,
    IReadOnlyList<FeaturedCategoryDto> RegionalCollections,
    BrandStoryDto BrandStory,
    IReadOnlyList<TestimonialDto> Testimonials);

public sealed record CategoryPageDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    string? ImageUrl,
    string? BannerImageUrl,
    string? SeoTitle,
    string? SeoDescription,
    string? SeoKeywords);

public enum ProductListSort
{
    Newest = 1,
    PriceAsc = 2,
    PriceDesc = 3,
    Name = 4,
}

public sealed record ProductListRequest(
    string? Query,
    string? CategorySlug,
    decimal? MinPrice,
    decimal? MaxPrice,
    ProductListSort Sort = ProductListSort.Newest,
    string? Cursor = null,
    int PageSize = 24,
    bool InStockOnly = false);

public sealed record ProductListPageDto(
    IReadOnlyList<ProductCardDto> Items,
    string? NextCursor,
    int PageSize);

public sealed record SubscribeNewsletterRequest(string Email);

public sealed record SubscribeNewsletterResponse(bool Subscribed);

public sealed record SubmitContactRequest(string Name, string Email, string Message);

public sealed record SubmitContactResponse(Guid Id, bool Received);

public static class CatalogErrorCodes
{
    public const string CategoryNotFound = "catalog.category_not_found";
    public const string InvalidCursor = "catalog.invalid_cursor";
    public const string InvalidPriceRange = "catalog.invalid_price_range";
    public const string InvalidPageSize = "catalog.invalid_page_size";
}