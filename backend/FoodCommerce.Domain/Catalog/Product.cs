using FoodCommerce.Domain.Common;

namespace FoodCommerce.Domain.Catalog;

public enum ProductStatus
{
    Draft = 1,
    Published = 2,
    Unpublished = 3,
    Archived = 4,
}

/// <summary>
/// A sellable product. Prices and stock live on <see cref="ProductVariant"/>; every product has at
/// least one variant, and the default variant supplies the product-level price shown on cards.
/// </summary>
public sealed class Product : AuditableEntity, IConcurrencyAware
{
    public Guid CategoryId { get; set; }

    public Category Category { get; set; } = null!;

    public Guid? SubcategoryId { get; set; }

    public Category? Subcategory { get; set; }

    public Guid? TaxClassId { get; set; }

    public TaxClass? TaxClass { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string? ShortDescription { get; set; }

    public string? Description { get; set; }

    public ProductStatus Status { get; set; } = ProductStatus.Draft;

    public bool IsFeatured { get; set; }

    public bool IsBestseller { get; set; }

    public bool IsNewArrival { get; set; }

    public DateTimeOffset? PublishedAtUtc { get; set; }

    public string? SeoTitle { get; set; }

    public string? SeoDescription { get; set; }

    public string? SeoKeywords { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public List<ProductVariant> Variants { get; } = [];

    public List<ProductImage> Images { get; } = [];

    public List<ProductAttribute> Attributes { get; } = [];
}

public sealed class ProductImage : Entity
{
    public Guid ProductId { get; set; }

    public Product Product { get; set; } = null!;

    /// <summary>Optional: image specific to a variant (e.g. 1 kg jar).</summary>
    public Guid? VariantId { get; set; }

    public ProductVariant? Variant { get; set; }

    public string Url { get; set; } = string.Empty;

    public string AltText { get; set; } = string.Empty;

    public int Width { get; set; }

    public int Height { get; set; }

    public int DisplayOrder { get; set; }

    public bool IsPrimary { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }
}

/// <summary>Sellable unit (e.g. Mango Pickle 500 g) with its own SKU, price and inventory.</summary>
public sealed class ProductVariant : AuditableEntity, IConcurrencyAware
{
    public Guid ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public string Sku { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>Net weight in grams used for shipping and per-unit pricing.</summary>
    public int? NetWeightGrams { get; set; }

    /// <summary>Human-readable package size, e.g. "500 g glass jar".</summary>
    public string? PackageSize { get; set; }

    /// <summary>Maximum retail price (MRP), the "base" price.</summary>
    public decimal BasePrice { get; set; }

    /// <summary>Regular selling price.</summary>
    public decimal SellingPrice { get; set; }

    /// <summary>Promotional price; when set and lower than <see cref="SellingPrice"/> it is charged.</summary>
    public decimal? DiscountPrice { get; set; }

    public string Currency { get; set; } = "INR";

    public bool IsDefault { get; set; }

    public bool IsActive { get; set; } = true;

    public int DisplayOrder { get; set; }

    /// <summary>Monotonic counter incremented on every price change; used by carts to detect drift.</summary>
    public int PriceVersion { get; set; } = 1;

    public byte[] RowVersion { get; set; } = [];

    public Inventory? Inventory { get; set; }

    public decimal EffectivePrice => DiscountPrice is { } d && d < SellingPrice ? d : SellingPrice;
}

public sealed class TaxClass : Entity
{
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>HSN code used on GST invoices.</summary>
    public string? HsnCode { get; set; }

    public decimal RatePercent { get; set; }

    /// <summary>When true, catalogue prices are GST-inclusive (default for Indian B2C).</summary>
    public bool PricesIncludeTax { get; set; } = true;

    public bool IsActive { get; set; } = true;
}
