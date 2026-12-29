using FoodCommerce.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FoodCommerce.Infrastructure.Persistence.Configurations;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories", Schemas.Catalog, t =>
            t.HasCheckConstraint("CK_Categories_NotOwnParent", "[ParentCategoryId] IS NULL OR [ParentCategoryId] <> [Id]"));

        builder.Property(c => c.Name).HasMaxLength(120).IsRequired();
        builder.Property(c => c.Slug).HasMaxLength(140).IsUnicode(false).IsRequired();
        builder.Property(c => c.Description).HasMaxLength(2000);
        builder.Property(c => c.ImageUrl).HasMaxLength(1024);
        builder.Property(c => c.BannerImageUrl).HasMaxLength(1024);
        builder.Property(c => c.SeoTitle).HasMaxLength(160);
        builder.Property(c => c.SeoDescription).HasMaxLength(320);
        builder.Property(c => c.SeoKeywords).HasMaxLength(512);

        builder.HasOne(c => c.ParentCategory)
            .WithMany(c => c.Children)
            .HasForeignKey(c => c.ParentCategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => c.Slug).IsUnique();
        builder.HasIndex(c => new { c.ParentCategoryId, c.DisplayOrder });
        builder.HasIndex(c => new { c.IsActive, c.IsVisible, c.ShowInNavigation, c.DisplayOrder });
    }
}

internal sealed class CategoryAttributeDefinitionConfiguration : IEntityTypeConfiguration<CategoryAttributeDefinition>
{
    public void Configure(EntityTypeBuilder<CategoryAttributeDefinition> builder)
    {
        builder.ToTable("CategoryAttributeDefinitions", Schemas.Catalog);
        builder.HasKey(x => new { x.CategoryId, x.AttributeDefinitionId });
        builder.HasOne(x => x.Category).WithMany(c => c.AttributeDefinitions).HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.AttributeDefinition).WithMany().HasForeignKey(x => x.AttributeDefinitionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => x.AttributeDefinitionId);
    }
}

internal sealed class TaxClassConfiguration : IEntityTypeConfiguration<TaxClass>
{
    public void Configure(EntityTypeBuilder<TaxClass> builder)
    {
        builder.ToTable("TaxClasses", Schemas.Catalog, t =>
            t.HasCheckConstraint("CK_TaxClasses_Rate", "[RatePercent] >= 0 AND [RatePercent] <= 100"));
        builder.Property(t => t.Code).HasMaxLength(32).IsUnicode(false).IsRequired();
        builder.Property(t => t.Name).HasMaxLength(100).IsRequired();
        builder.Property(t => t.HsnCode).HasMaxLength(16).IsUnicode(false);
        builder.Property(t => t.RatePercent).HasPrecision(5, 2);
        builder.HasIndex(t => t.Code).IsUnique();
    }
}

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products", Schemas.Catalog);
        builder.Property(p => p.Name).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Slug).HasMaxLength(220).IsUnicode(false).IsRequired();
        builder.Property(p => p.ShortDescription).HasMaxLength(500);
        builder.Property(p => p.Description).HasColumnType(Schemas.LongText);
        builder.Property(p => p.SeoTitle).HasMaxLength(160);
        builder.Property(p => p.SeoDescription).HasMaxLength(320);
        builder.Property(p => p.SeoKeywords).HasMaxLength(512);

        builder.HasOne(p => p.Category).WithMany().HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.Subcategory).WithMany().HasForeignKey(p => p.SubcategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(p => p.TaxClass).WithMany().HasForeignKey(p => p.TaxClassId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => p.Slug).IsUnique();
        builder.HasIndex(p => new { p.CategoryId, p.Status, p.PublishedAtUtc });
        builder.HasIndex(p => new { p.SubcategoryId, p.Status });
        builder.HasIndex(p => new { p.Status, p.IsFeatured });
        builder.HasIndex(p => new { p.Status, p.IsBestseller });
        builder.HasIndex(p => new { p.Status, p.IsNewArrival, p.PublishedAtUtc });
    }
}

internal sealed class CategoryImageConfiguration : IEntityTypeConfiguration<CategoryImage>
{
    public void Configure(EntityTypeBuilder<CategoryImage> builder)
    {
        builder.ToTable("CategoryImages", Schemas.Catalog);
        builder.Property(i => i.Url).HasMaxLength(1024).IsRequired();
        builder.Property(i => i.AltText).HasMaxLength(256).IsRequired();
        builder.HasOne(i => i.Category).WithMany(c => c.Images).HasForeignKey(i => i.CategoryId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(i => new { i.CategoryId, i.DisplayOrder });
    }
}

internal sealed class ProductImageConfiguration : IEntityTypeConfiguration<ProductImage>
{
    public void Configure(EntityTypeBuilder<ProductImage> builder)
    {
        builder.ToTable("ProductImages", Schemas.Catalog);
        builder.Property(i => i.Url).HasMaxLength(1024).IsRequired();
        builder.Property(i => i.AltText).HasMaxLength(256).IsRequired();
        builder.HasOne(i => i.Product).WithMany(p => p.Images).HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Cascade);

        // NoAction avoids multiple cascade paths (Product -> Variant -> Image and Product -> Image).
        builder.HasOne(i => i.Variant).WithMany().HasForeignKey(i => i.VariantId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(i => new { i.ProductId, i.DisplayOrder });
        builder.HasIndex(i => i.VariantId);
    }
}

internal sealed class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
{
    public void Configure(EntityTypeBuilder<ProductVariant> builder)
    {
        builder.ToTable("ProductVariants", Schemas.Catalog, t =>
        {
            t.HasCheckConstraint("CK_ProductVariants_Prices_NonNegative", "[BasePrice] >= 0 AND [SellingPrice] >= 0 AND ([DiscountPrice] IS NULL OR [DiscountPrice] >= 0)");
            t.HasCheckConstraint("CK_ProductVariants_Selling_LTE_Base", "[SellingPrice] <= [BasePrice]");
            t.HasCheckConstraint("CK_ProductVariants_Discount_LTE_Selling", "[DiscountPrice] IS NULL OR [DiscountPrice] <= [SellingPrice]");
            t.HasCheckConstraint("CK_ProductVariants_NetWeight", "[NetWeightGrams] IS NULL OR [NetWeightGrams] > 0");
        });

        builder.Ignore(v => v.EffectivePrice);
        builder.Property(v => v.Sku).HasMaxLength(64).IsUnicode(false).IsRequired();
        builder.Property(v => v.Name).HasMaxLength(100).IsRequired();
        builder.Property(v => v.PackageSize).HasMaxLength(100);
        builder.Property(v => v.Currency).HasMaxLength(3).IsUnicode(false).IsFixedLength().IsRequired();

        builder.HasOne(v => v.Product).WithMany(p => p.Variants).HasForeignKey(v => v.ProductId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(v => v.Sku).IsUnique();
        builder.HasIndex(v => new { v.ProductId, v.DisplayOrder });
        builder.HasIndex(v => v.ProductId).IsUnique().HasFilter("[IsDefault] = 1").HasDatabaseName("UX_ProductVariants_OneDefaultPerProduct");
    }
}

internal sealed class AttributeDefinitionConfiguration : IEntityTypeConfiguration<AttributeDefinition>
{
    public void Configure(EntityTypeBuilder<AttributeDefinition> builder)
    {
        builder.ToTable("AttributeDefinitions", Schemas.Catalog);
        builder.Property(a => a.Code).HasMaxLength(64).IsUnicode(false).IsRequired();
        builder.Property(a => a.Name).HasMaxLength(100).IsRequired();
        builder.Property(a => a.Group).HasMaxLength(64);
        builder.Property(a => a.Unit).HasMaxLength(32);
        builder.Property(a => a.AllowedValuesJson).HasColumnType(Schemas.LongText);
        builder.HasIndex(a => a.Code).IsUnique();
    }
}

internal sealed class ProductAttributeConfiguration : IEntityTypeConfiguration<ProductAttribute>
{
    public void Configure(EntityTypeBuilder<ProductAttribute> builder)
    {
        builder.ToTable("ProductAttributes", Schemas.Catalog);
        builder.Property(a => a.Value).HasMaxLength(4000).IsRequired();
        builder.HasOne(a => a.Product).WithMany(p => p.Attributes).HasForeignKey(a => a.ProductId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(a => a.AttributeDefinition).WithMany().HasForeignKey(a => a.AttributeDefinitionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(a => new { a.ProductId, a.AttributeDefinitionId }).IsUnique();
        builder.HasIndex(a => a.AttributeDefinitionId);
    }
}

internal sealed class InventoryConfiguration : IEntityTypeConfiguration<Inventory>
{
    public void Configure(EntityTypeBuilder<Inventory> builder)
    {
        builder.ToTable("Inventory", Schemas.Catalog, t =>
        {
            t.HasCheckConstraint("CK_Inventory_OnHand", "[QuantityOnHand] >= 0");
            t.HasCheckConstraint("CK_Inventory_Reserved", "[QuantityReserved] >= 0 AND [QuantityReserved] <= [QuantityOnHand]");
            t.HasCheckConstraint("CK_Inventory_LowStock", "[LowStockThreshold] >= 0");
        });
        builder.HasKey(i => i.VariantId);
        builder.Ignore(i => i.QuantityAvailable);
        builder.HasOne(i => i.Variant).WithOne(v => v.Inventory).HasForeignKey<Inventory>(i => i.VariantId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class PriceHistoryConfiguration : IEntityTypeConfiguration<PriceHistory>
{
    public void Configure(EntityTypeBuilder<PriceHistory> builder)
    {
        builder.ToTable("PriceHistory", Schemas.Catalog);
        builder.Property(p => p.Reason).HasMaxLength(500);
        builder.HasOne(p => p.Variant).WithMany().HasForeignKey(p => p.VariantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(p => new { p.VariantId, p.ChangedAtUtc }).IsDescending(false, true);
    }
}
