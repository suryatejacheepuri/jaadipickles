using FoodCommerce.Application.Catalog;
using FoodCommerce.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace FoodCommerce.Infrastructure.Catalog;

internal static class ProductCardProjection
{
    internal static IQueryable<Product> Published(this IQueryable<Product> products) =>
        products.Where(p => p.Status == ProductStatus.Published && p.PublishedAtUtc != null);

    internal static IQueryable<ProductCardDto> ToProductCards(this IQueryable<Product> products) =>
        products.Select(p => new ProductCardDto(
            p.Id,
            p.Variants.Where(v => v.IsDefault && v.IsActive).Select(v => v.Id).First(),
            p.Name,
            p.Slug,
            p.ShortDescription,
            p.Subcategory != null ? p.Subcategory.Name : p.Category.Name,
            p.Subcategory != null ? p.Subcategory.Slug : p.Category.Slug,
            p.Images
                .OrderByDescending(i => i.IsPrimary)
                .ThenBy(i => i.DisplayOrder)
                .Select(i => i.Url)
                .FirstOrDefault(),
            p.Images
                .OrderByDescending(i => i.IsPrimary)
                .ThenBy(i => i.DisplayOrder)
                .Select(i => i.AltText)
                .FirstOrDefault(),
            p.Variants
                .Where(v => v.IsDefault && v.IsActive)
                .Select(v => v.DiscountPrice != null && v.DiscountPrice < v.SellingPrice
                    ? v.DiscountPrice.Value
                    : v.SellingPrice)
                .First(),
            p.Variants
                .Where(v => v.IsDefault && v.IsActive)
                .Select(v => v.DiscountPrice != null && v.DiscountPrice < v.SellingPrice
                    ? (decimal?)v.SellingPrice
                    : null)
                .FirstOrDefault(),
            p.Variants.Where(v => v.IsDefault && v.IsActive).Select(v => v.Currency).First(),
            p.Variants.Where(v => v.IsDefault && v.IsActive).Select(v => v.PriceVersion).First(),
            p.Variants
                .Where(v => v.IsDefault && v.IsActive)
                .Select(v =>
                    v.Inventory == null
                    || !v.Inventory.TrackInventory
                    || v.Inventory.QuantityOnHand - v.Inventory.QuantityReserved > 0)
                .First(),
            p.IsBestseller,
            p.IsNewArrival,
            p.IsFeatured));

    internal static IQueryable<Product> WithDefaultVariantPriceFilters(
        this IQueryable<Product> products,
        decimal? minPrice,
        decimal? maxPrice,
        bool inStockOnly)
    {
        if (minPrice is not null)
        {
            products = products.Where(p => p.Variants.Any(v =>
                v.IsDefault && v.IsActive
                && (v.DiscountPrice != null && v.DiscountPrice < v.SellingPrice ? v.DiscountPrice : v.SellingPrice) >= minPrice));
        }

        if (maxPrice is not null)
        {
            products = products.Where(p => p.Variants.Any(v =>
                v.IsDefault && v.IsActive
                && (v.DiscountPrice != null && v.DiscountPrice < v.SellingPrice ? v.DiscountPrice : v.SellingPrice) <= maxPrice));
        }

        if (inStockOnly)
        {
            products = products.Where(p => p.Variants.Any(v =>
                v.IsDefault && v.IsActive
                && (v.Inventory == null || !v.Inventory.TrackInventory
                    || v.Inventory.QuantityOnHand - v.Inventory.QuantityReserved > 0)));
        }

        return products;
    }

    internal static IQueryable<Product> WithSearch(this IQueryable<Product> products, string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return products;
        }

        var term = query.Trim();
        var like = $"%{term}%";
        return products.Where(p =>
            EF.Functions.Like(p.Name, like)
            || EF.Functions.Like(p.Slug, like)
            || (p.ShortDescription != null && EF.Functions.Like(p.ShortDescription, like))
            || (p.Description != null && EF.Functions.Like(p.Description, like))
            || (p.SeoKeywords != null && EF.Functions.Like(p.SeoKeywords, like))
            || EF.Functions.Like(p.Category.Name, like));
    }
}