using FoodCommerce.Application.Catalog;
using FoodCommerce.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace FoodCommerce.Infrastructure.Catalog;

internal sealed partial class CatalogQueries
{
    private static readonly TimeSpan SitemapCacheDuration = TimeSpan.FromMinutes(15);
    private const string SitemapCacheKey = CatalogCacheKeys.Sitemap;

    public async Task<IReadOnlyList<SitemapEntryDto>> GetSitemapEntriesAsync(CancellationToken cancellationToken) =>
        await cache.GetOrCreateAsync(SitemapCacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = SitemapCacheDuration;
            return await LoadSitemapEntriesAsync(cancellationToken);
        }) ?? [];

    private async Task<IReadOnlyList<SitemapEntryDto>> LoadSitemapEntriesAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var entries = new List<SitemapEntryDto>
        {
            new("/", now),
            new("/shop", now),
            new("/about", now),
            new("/contact", now),
        };

        var categories = await db.Categories.AsNoTracking()
            .Where(c => c.IsActive && c.IsVisible)
            .Select(c => new { c.Slug, c.UpdatedAtUtc })
            .ToListAsync(cancellationToken);

        foreach (var c in categories)
        {
            entries.Add(new($"/categories/{c.Slug}", c.UpdatedAtUtc));
        }

        var products = await db.Products.AsNoTracking()
            .Where(p => p.Status == ProductStatus.Published)
            .Select(p => new { p.Slug, p.UpdatedAtUtc, p.PublishedAtUtc })
            .ToListAsync(cancellationToken);

        foreach (var p in products)
        {
            entries.Add(new($"/products/{p.Slug}", p.UpdatedAtUtc ?? p.PublishedAtUtc));
        }

        return entries;
    }
}