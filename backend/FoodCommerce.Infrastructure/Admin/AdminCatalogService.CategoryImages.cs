using FoodCommerce.Application.Admin;
using FoodCommerce.Domain.Catalog;

namespace FoodCommerce.Infrastructure.Admin;

internal sealed partial class AdminCatalogService
{
    private void ApplyCategoryImages(Category category, IReadOnlyList<UpsertAdminCategoryImageRequest> images, DateTimeOffset now)
    {
        foreach (var img in images)
        {
            category.Images.Add(new CategoryImage
            {
                Category = category,
                Url = CanonicalCatalogMediaUrl(img.Url),
                AltText = string.IsNullOrWhiteSpace(img.AltText) ? category.Name : img.AltText.Trim(),
                Width = img.Width,
                Height = img.Height,
                DisplayOrder = img.DisplayOrder,
                IsPrimary = img.IsPrimary,
                IsBanner = img.IsBanner,
                CreatedAtUtc = now,
            });
        }
    }

    private void SyncCategoryImages(Category category, IReadOnlyList<UpsertAdminCategoryImageRequest> images, DateTimeOffset now)
    {
        category.Images.Clear();
        ApplyCategoryImages(category, images, now);
    }

    private static void ApplyLegacyCategoryUrls(Category category)
    {
        var ordered = category.Images.OrderBy(i => i.DisplayOrder).ToList();
        category.ImageUrl = ordered.FirstOrDefault(i => i.IsPrimary)?.Url ?? ordered.FirstOrDefault()?.Url ?? category.ImageUrl;
        category.BannerImageUrl = ordered.FirstOrDefault(i => i.IsBanner)?.Url ?? category.BannerImageUrl;
    }
}