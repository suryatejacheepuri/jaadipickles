using FoodCommerce.Domain.Common;

namespace FoodCommerce.Domain.Catalog;

/// <summary>
/// Admin-managed, hierarchical category (e.g. Pickles &gt; Mango Pickles). Nothing in the platform
/// hardcodes categories; navigation and storefront sections are driven from this table.
/// </summary>
public sealed class Category : AuditableEntity
{
    public Guid? ParentCategoryId { get; set; }

    public Category? ParentCategory { get; set; }

    public List<Category> Children { get; } = [];

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? ImageUrl { get; set; }

    public string? BannerImageUrl { get; set; }

    public int DisplayOrder { get; set; }

    /// <summary>Shown in navigation and storefront when true and <see cref="IsActive"/>.</summary>
    public bool IsVisible { get; set; } = true;

    /// <summary>Deactivated categories are retained for history but cannot be assigned or browsed.</summary>
    public bool IsActive { get; set; } = true;

    public bool ShowInNavigation { get; set; } = true;

    public string? SeoTitle { get; set; }

    public string? SeoDescription { get; set; }

    public string? SeoKeywords { get; set; }

    public List<CategoryAttributeDefinition> AttributeDefinitions { get; } = [];
}

/// <summary>Declares which configurable attributes apply to products in a category.</summary>
public sealed class CategoryAttributeDefinition
{
    public Guid CategoryId { get; set; }

    public Category Category { get; set; } = null!;

    public Guid AttributeDefinitionId { get; set; }

    public AttributeDefinition AttributeDefinition { get; set; } = null!;

    public bool IsRequired { get; set; }

    public int DisplayOrder { get; set; }
}
