using FoodCommerce.Domain.Catalog;
using FoodCommerce.Domain.Commerce;

namespace FoodCommerce.Application.Admin;

public sealed record AdminDashboardDto(
    DateOnly PeriodFrom,
    DateOnly PeriodTo,
    int TotalOrders,
    decimal TotalRevenueInr,
    int TotalCustomers,
    int TotalProducts,
    int PendingOrders,
    int LowStockVariantCount,
    IReadOnlyList<AdminLowStockVariantDto> LowStockVariants,
    IReadOnlyList<AdminRecentOrderDto> RecentOrders,
    IReadOnlyList<AdminBestsellerDto> Bestsellers);

public sealed record AdminLowStockVariantDto(
    Guid VariantId,
    Guid ProductId,
    string ProductName,
    string VariantName,
    string Sku,
    int QuantityAvailable,
    int LowStockThreshold);

public sealed record AdminRecentOrderDto(
    Guid Id,
    string OrderNumber,
    string Status,
    string PaymentStatus,
    decimal GrandTotal,
    DateTimeOffset PlacedAtUtc);

public sealed record AdminBestsellerDto(Guid ProductId, string Name, string Slug, int UnitsSold);

public sealed record AdminCategoryListItemDto(
    Guid Id,
    string Name,
    string Slug,
    Guid? ParentCategoryId,
    string? ParentName,
    int DisplayOrder,
    bool IsActive,
    bool IsVisible,
    bool ShowInNavigation,
    string? ImageUrl);

public sealed record AdminCategoryImageDto(
    Guid Id,
    string Url,
    string AltText,
    int Width,
    int Height,
    int DisplayOrder,
    bool IsPrimary,
    bool IsBanner);

public sealed record UpsertAdminCategoryImageRequest(
    Guid? Id,
    string Url,
    string AltText,
    int Width,
    int Height,
    int DisplayOrder,
    bool IsPrimary,
    bool IsBanner);

public sealed record AdminCategoryDetailDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    Guid? ParentCategoryId,
    int DisplayOrder,
    bool IsActive,
    bool IsVisible,
    bool ShowInNavigation,
    string? ImageUrl,
    string? BannerImageUrl,
    string? SeoTitle,
    string? SeoDescription,
    string? SeoKeywords,
    IReadOnlyList<AdminCategoryImageDto> Images);

public sealed record UpsertAdminCategoryRequest(
    string Name,
    string? Slug,
    string? Description,
    Guid? ParentCategoryId,
    int DisplayOrder,
    bool IsActive,
    bool IsVisible,
    bool ShowInNavigation,
    string? ImageUrl,
    string? BannerImageUrl,
    string? SeoTitle,
    string? SeoDescription,
    string? SeoKeywords,
    IReadOnlyList<UpsertAdminCategoryImageRequest>? Images);

public sealed record AdminProductInventoryExportRowDto(
    string ProductName,
    string CategoryName,
    string VariantName,
    int? NetWeightGrams,
    string Sku,
    decimal SellingPrice,
    decimal? DiscountPrice,
    decimal EffectivePrice,
    bool TrackInventory,
    int QuantityOnHand,
    int QuantityReserved);

public sealed record AdminOrderExportRowDto(
    string OrderNumber,
    DateTimeOffset PlacedAtUtc,
    string Channel,
    string CustomerName,
    string CustomerMobile,
    string Status,
    string PaymentStatus,
    decimal GrandTotal,
    decimal OfflineCashAmount,
    decimal OfflineUpiAmount,
    string? ServedByName,
    int ItemCount);

public sealed record AdminProductListItemDto(
    Guid Id,
    string Name,
    string Slug,
    string CategoryName,
    string Status,
    bool IsFeatured,
    bool IsBestseller,
    decimal DefaultPrice,
    bool InStock,
    DateTimeOffset? PublishedAtUtc);

public sealed record AdminProductDetailDto(
    Guid Id,
    string Name,
    string Slug,
    string? ShortDescription,
    string? Description,
    Guid CategoryId,
    Guid? SubcategoryId,
    Guid? TaxClassId,
    ProductStatus Status,
    bool IsFeatured,
    bool IsBestseller,
    bool IsNewArrival,
    string? SeoTitle,
    string? SeoDescription,
    string? SeoKeywords,
    byte[] RowVersion,
    IReadOnlyList<AdminVariantDto> Variants,
    IReadOnlyList<AdminProductImageDto> Images,
    IReadOnlyList<AdminProductAttributeValueDto> Attributes);

public sealed record AdminVariantDto(
    Guid Id,
    string Sku,
    string Name,
    string? PackageSize,
    int? NetWeightGrams,
    decimal BasePrice,
    decimal SellingPrice,
    decimal? DiscountPrice,
    bool IsDefault,
    bool IsActive,
    int DisplayOrder,
    int PriceVersion,
    byte[] RowVersion,
    AdminInventoryDto? Inventory);

public sealed record AdminInventoryDto(int QuantityOnHand, int QuantityReserved, int LowStockThreshold, bool TrackInventory, byte[] RowVersion);

public sealed record AdminProductImageDto(Guid Id, string Url, string AltText, int Width, int Height, int DisplayOrder, bool IsPrimary, Guid? VariantId);

public sealed record AdminProductAttributeValueDto(Guid AttributeDefinitionId, string Code, string Name, string Value);

public sealed record UpsertAdminProductRequest(
    string Name,
    string? Slug,
    string? ShortDescription,
    string? Description,
    Guid CategoryId,
    Guid? SubcategoryId,
    Guid? TaxClassId,
    ProductStatus Status,
    bool IsFeatured,
    bool IsBestseller,
    bool IsNewArrival,
    string? SeoTitle,
    string? SeoDescription,
    string? SeoKeywords,
    byte[]? RowVersion,
    IReadOnlyList<UpsertAdminVariantRequest> Variants,
    IReadOnlyList<UpsertAdminProductImageRequest> Images,
    IReadOnlyList<AdminProductAttributeValueDto> Attributes);

public sealed record UpsertAdminVariantRequest(
    Guid? Id,
    string Sku,
    string Name,
    string? PackageSize,
    int? NetWeightGrams,
    decimal BasePrice,
    decimal SellingPrice,
    decimal? DiscountPrice,
    bool IsDefault,
    bool IsActive,
    int DisplayOrder,
    byte[]? RowVersion,
    AdminInventoryDto? Inventory);

public sealed record UpsertAdminProductImageRequest(
    Guid? Id,
    string Url,
    string AltText,
    int Width,
    int Height,
    int DisplayOrder,
    bool IsPrimary,
    Guid? VariantId);

public sealed record UpdateVariantPriceRequest(
    decimal BasePrice,
    decimal SellingPrice,
    decimal? DiscountPrice,
    string? Reason,
    byte[] RowVersion);

public sealed record UpdateVariantPriceResponse(
    Guid VariantId,
    int PriceVersion,
    decimal EffectivePrice,
    DateTimeOffset ChangedAtUtc);

public sealed record AdjustVariantInventoryRequest(
    int QuantityOnHand,
    int LowStockThreshold,
    bool TrackInventory,
    string? Reason,
    byte[] RowVersion);

public sealed record PriceHistoryEntryDto(
    Guid Id,
    decimal OldSellingPrice,
    decimal NewSellingPrice,
    decimal? OldDiscountPrice,
    decimal? NewDiscountPrice,
    int PriceVersion,
    Guid? ChangedByUserId,
    string? Reason,
    DateTimeOffset ChangedAtUtc);

public sealed record AdminBannerDto(
    Guid Id,
    BannerPlacement Placement,
    string Title,
    string? Subtitle,
    string? CallToActionText,
    string? LinkUrl,
    string DesktopImageUrl,
    string? MobileImageUrl,
    string AltText,
    Guid? CategoryId,
    int DisplayOrder,
    DateTimeOffset? StartsAtUtc,
    DateTimeOffset? EndsAtUtc,
    bool IsActive);

public sealed record UpsertAdminBannerRequest(
    BannerPlacement Placement,
    string Title,
    string? Subtitle,
    string? CallToActionText,
    string? LinkUrl,
    string DesktopImageUrl,
    string? MobileImageUrl,
    string AltText,
    Guid? CategoryId,
    int DisplayOrder,
    DateTimeOffset? StartsAtUtc,
    DateTimeOffset? EndsAtUtc,
    bool IsActive);

public sealed record AdminTaxClassDto(Guid Id, string Code, string Name, decimal RatePercent);

public sealed record AttributeDefinitionDto(
    Guid Id,
    string Code,
    string Name,
    string? Group,
    AttributeDataType DataType,
    string? Unit,
    bool IsVisibleOnProductPage);

public static class AdminErrorCodes
{
    public const string CategoryNotFound = "admin.category_not_found";
    public const string CategorySlugTaken = "admin.category_slug_taken";
    public const string CategoryHasProducts = "admin.category_has_products";
    public const string ProductNotFound = "admin.product_not_found";
    public const string ProductSlugTaken = "admin.product_slug_taken";
    public const string VariantNotFound = "admin.variant_not_found";
    public const string SkuTaken = "admin.sku_taken";
    public const string InvalidPrices = "admin.invalid_prices";
    public const string InvalidInventory = "admin.invalid_inventory";
    public const string ConcurrencyConflict = "admin.concurrency_conflict";
    public const string BannerNotFound = "admin.banner_not_found";
    public const string TaxClassNotFound = "admin.tax_class_not_found";
}