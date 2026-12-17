using FoodCommerce.Domain.Common;

namespace FoodCommerce.Domain.Catalog;

public enum AttributeDataType
{
    Text = 1,
    LongText = 2,
    Number = 3,
    Boolean = 4,
    SingleSelect = 5,
    MultiSelect = 6,
    Date = 7,
    Duration = 8,
}

/// <summary>
/// A configurable food attribute (ingredients, spice level, shelf life, allergens, veg/non-veg ...).
/// New attributes are data, not schema changes.
/// </summary>
public sealed class AttributeDefinition : AuditableEntity
{
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Group { get; set; }

    public AttributeDataType DataType { get; set; }

    public string? Unit { get; set; }

    /// <summary>JSON array of allowed values for select types.</summary>
    public string? AllowedValuesJson { get; set; }

    public bool IsFilterable { get; set; }

    public bool IsVisibleOnProductPage { get; set; } = true;

    public int DisplayOrder { get; set; }

    public bool IsActive { get; set; } = true;
}

public sealed class ProductAttribute : Entity
{
    public Guid ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public Guid AttributeDefinitionId { get; set; }

    public AttributeDefinition AttributeDefinition { get; set; } = null!;

    /// <summary>Value serialised per <see cref="AttributeDefinition.DataType"/> (JSON array for multi-select).</summary>
    public string Value { get; set; } = string.Empty;
}

/// <summary>Stock for one variant. Protected by optimistic concurrency.</summary>
public sealed class Inventory : IConcurrencyAware
{
    public Guid VariantId { get; set; }

    public ProductVariant Variant { get; set; } = null!;

    public int QuantityOnHand { get; set; }

    /// <summary>Units held by orders awaiting payment confirmation.</summary>
    public int QuantityReserved { get; set; }

    public int LowStockThreshold { get; set; } = 5;

    public bool TrackInventory { get; set; } = true;

    public DateTimeOffset UpdatedAtUtc { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public int QuantityAvailable => Math.Max(0, QuantityOnHand - QuantityReserved);
}

/// <summary>Immutable record of every variant price change (who, when, before/after).</summary>
public sealed class PriceHistory : Entity
{
    public Guid VariantId { get; set; }

    public ProductVariant Variant { get; set; } = null!;

    public decimal OldBasePrice { get; set; }

    public decimal NewBasePrice { get; set; }

    public decimal OldSellingPrice { get; set; }

    public decimal NewSellingPrice { get; set; }

    public decimal? OldDiscountPrice { get; set; }

    public decimal? NewDiscountPrice { get; set; }

    public int PriceVersion { get; set; }

    public Guid? ChangedByUserId { get; set; }

    public string? Reason { get; set; }

    public DateTimeOffset ChangedAtUtc { get; set; }
}
