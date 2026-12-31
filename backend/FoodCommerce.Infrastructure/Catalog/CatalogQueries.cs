using System.Globalization;
using System.Text.Json;
using FluentValidation;
using FoodCommerce.Application.Catalog;
using FoodCommerce.Application.Common;
using FoodCommerce.Domain.Catalog;
using FoodCommerce.Domain.Commerce;
using FoodCommerce.Domain.Platform;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace FoodCommerce.Infrastructure.Catalog;

internal sealed partial class CatalogQueries(
    IApplicationDbContext db,
    IMemoryCache cache,
    TimeProvider timeProvider,
    IValidator<SubscribeNewsletterRequest> newsletterValidator,
    IValidator<SubmitContactRequest> contactValidator,
    ILogger<CatalogQueries> logger) : ICatalogQueries
{
    private static readonly TimeSpan NavigationCacheDuration = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan HomepageCacheDuration = TimeSpan.FromMinutes(2);
    private const string NavigationCacheKey = CatalogCacheKeys.Navigation;
    private const string HomepageCacheKey = CatalogCacheKeys.Homepage;
    private const int HomepageSectionSize = 8;
    private const int MaxPageSize = 48;

    private static readonly string[] RegionalCategoryNameTokens =
        ["andhra", "tamil", "karnataka", "kerala", "telangana", "chettinad"];

    public async Task<IReadOnlyList<NavigationCategoryDto>> GetNavigationAsync(CancellationToken cancellationToken) =>
        await cache.GetOrCreateAsync(NavigationCacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = NavigationCacheDuration;
            return await LoadNavigationAsync(cancellationToken);
        }) ?? [];

    public async Task<HomepageDto> GetHomepageAsync(CancellationToken cancellationToken)
    {
        var cached = await cache.GetOrCreateAsync(HomepageCacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = HomepageCacheDuration;
            return await LoadHomepageAsync(cancellationToken);
        });
        return cached ?? await LoadHomepageAsync(cancellationToken);
    }

    public async Task<Result<CategoryPageDto>> GetCategoryBySlugAsync(string slug, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(slug))
        {
            return new Error(CatalogErrorCodes.CategoryNotFound, "Category not found.", ErrorType.NotFound);
        }

        var normalized = slug.Trim().ToLowerInvariant();
        var category = await db.Categories.AsNoTracking()
            .Where(c => c.Slug == normalized && c.IsActive && c.IsVisible)
            .Select(c => new CategoryPageDto(
                c.Id,
                c.Name,
                c.Slug,
                c.Description,
                c.ImageUrl,
                c.BannerImageUrl,
                c.SeoTitle,
                c.SeoDescription,
                c.SeoKeywords))
            .SingleOrDefaultAsync(cancellationToken);

        return category is null
            ? new Error(CatalogErrorCodes.CategoryNotFound, "Category not found.", ErrorType.NotFound)
            : category;
    }

    public async Task<Result<ProductListPageDto>> ListProductsAsync(ProductListRequest request, CancellationToken cancellationToken)
    {
        if (request.PageSize is <= 0 or > MaxPageSize)
        {
            return new Error(
                CatalogErrorCodes.InvalidPageSize,
                $"Page size must be between 1 and {MaxPageSize}.",
                ErrorType.Validation,
                new Dictionary<string, string[]> { ["pageSize"] = [$"Page size must be between 1 and {MaxPageSize}."] });
        }

        if (request.MinPrice is not null && request.MaxPrice is not null && request.MinPrice > request.MaxPrice)
        {
            return new Error(
                CatalogErrorCodes.InvalidPriceRange,
                "Minimum price cannot be greater than maximum price.",
                ErrorType.Validation,
                new Dictionary<string, string[]>
                {
                    ["minPrice"] = ["Adjust the minimum price."],
                    ["maxPrice"] = ["Adjust the maximum price."],
                });
        }

        var pageSize = request.PageSize;

        if (request.MinPrice is not null && request.MaxPrice is not null && request.MinPrice > request.MaxPrice)
        {
            return new Error(CatalogErrorCodes.InvalidPriceRange, "Min price cannot exceed max price.", ErrorType.Validation);
        }

        if (request.MinPrice is not null && request.MaxPrice is not null && request.MinPrice > request.MaxPrice)
        {
            return new Error(
                CatalogErrorCodes.InvalidPriceRange,
                "Minimum price cannot be greater than maximum price.",
                ErrorType.Validation);
        }

        var products = db.Products.AsNoTracking().Published();

        if (!string.IsNullOrWhiteSpace(request.CategorySlug))
        {
            var categorySlug = request.CategorySlug.Trim().ToLowerInvariant();
            products = products.Where(p =>
                p.Category.Slug == categorySlug
                || (p.Subcategory != null && p.Subcategory.Slug == categorySlug));
        }

        products = products.WithSearch(request.Query)
            .WithDefaultVariantPriceFilters(request.MinPrice, request.MaxPrice, request.InStockOnly);

        if (!string.IsNullOrWhiteSpace(request.Cursor))
        {
            if (!ProductListCursor.TryDecode(request.Cursor, out var cursorId, out var cursorPublishedAt, out var cursorSortKey))
            {
                return new Error(CatalogErrorCodes.InvalidCursor, "Invalid pagination cursor.", ErrorType.Validation);
            }

            products = ApplyCursorFilter(products, request.Sort, cursorId, cursorPublishedAt, cursorSortKey);
        }

        products = ApplySort(products, request.Sort);

        var page = await products.Take(pageSize + 1).ToProductCards().ToListAsync(cancellationToken);

        string? nextCursor = null;
        if (page.Count > pageSize)
        {
            var last = page[pageSize - 1];
            page = page.Take(pageSize).ToList();
            var publishedAt = await db.Products.AsNoTracking()
                .Where(p => p.Id == last.Id)
                .Select(p => p.PublishedAtUtc!.Value)
                .SingleAsync(cancellationToken);
            nextCursor = BuildNextCursor(last, request.Sort, publishedAt);
        }

        return new ProductListPageDto(page, nextCursor, pageSize);
    }

    public async Task<Result<ProductDetailDto>> GetProductBySlugAsync(string slug, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(slug))
        {
            return new Error(CatalogErrorCodes.ProductNotFound, "Product not found.", ErrorType.NotFound);
        }

        var normalized = CatalogSlug.Normalize(slug);
        var product = await db.Products.AsNoTracking().Published()
            .Where(p => p.Slug == normalized)
            .Select(p => new ProductDetailDto(
                p.Id,
                p.Name,
                p.Slug,
                p.ShortDescription,
                p.Description,
                p.Category.Name,
                p.Category.Slug,
                p.Subcategory != null ? p.Subcategory.Name : null,
                p.Subcategory != null ? p.Subcategory.Slug : null,
                p.Images.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.DisplayOrder)
                    .Select(i => new ProductImageDto(i.Id, i.Url, i.AltText, i.Width, i.Height, i.DisplayOrder, i.IsPrimary, i.VariantId))
                    .ToList(),
                p.Variants.Where(v => v.IsActive)
                    .OrderBy(v => v.NetWeightGrams ?? int.MaxValue)
                    .ThenBy(v => v.DisplayOrder)
                    .Select(v => new ProductVariantDetailDto(
                        v.Id,
                        v.Sku,
                        v.Name,
                        v.PackageSize,
                        v.NetWeightGrams,
                        v.BasePrice,
                        v.SellingPrice,
                        v.DiscountPrice,
                        v.DiscountPrice != null && v.DiscountPrice < v.SellingPrice ? v.DiscountPrice.Value : v.SellingPrice,
                        v.Currency,
                        v.Inventory == null || !v.Inventory.TrackInventory || v.Inventory.QuantityOnHand - v.Inventory.QuantityReserved > 0,
                        v.Inventory == null ? 0 : Math.Max(0, v.Inventory.QuantityOnHand - v.Inventory.QuantityReserved),
                        v.IsDefault,
                        v.PriceVersion))
                    .ToList(),
                p.Attributes
                    .Where(a => a.AttributeDefinition.IsActive && a.AttributeDefinition.IsVisibleOnProductPage)
                    .OrderBy(a => a.AttributeDefinition.DisplayOrder)
                    .Select(a => new ProductAttributeDto(
                        a.AttributeDefinition.Code,
                        a.AttributeDefinition.Name,
                        a.AttributeDefinition.Group,
                        a.AttributeDefinition.DataType.ToString(),
                        a.AttributeDefinition.Unit,
                        a.Value,
                        a.AttributeDefinition.DisplayOrder))
                    .ToList(),
                p.IsBestseller,
                p.IsNewArrival,
                p.IsFeatured,
                p.SeoTitle,
                p.SeoDescription,
                p.SeoKeywords))
            .SingleOrDefaultAsync(cancellationToken);

        return product is null
            ? new Error(CatalogErrorCodes.ProductNotFound, "Product not found.", ErrorType.NotFound)
            : product;
    }

    public async Task<Result<SubscribeNewsletterResponse>> SubscribeNewsletterAsync(
        SubscribeNewsletterRequest request,
        CancellationToken cancellationToken)
    {
        var validation = await newsletterValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = validation.Errors
                .GroupBy(e => JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName))
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
            return Error.Validation(errors);
        }

        LogNewsletterSubscription(logger, request.Email.Trim());
        return new SubscribeNewsletterResponse(true);
    }

    public async Task<Result<SubmitContactResponse>> SubmitContactAsync(
        SubmitContactRequest request,
        ClientContext client,
        CancellationToken cancellationToken)
    {
        var validation = await contactValidator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = validation.Errors
                .GroupBy(e => JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName))
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
            return Error.Validation(errors);
        }

        var now = timeProvider.GetUtcNow();
        var message = ContactMessage.Create(
            request.Name.Trim(),
            request.Email.Trim(),
            request.Message.Trim(),
            now,
            client.IpAddress,
            client.UserAgent);

        db.ContactMessages.Add(message);
        await db.SaveChangesAsync(cancellationToken);

        LogContactSubmitted(logger, message.Id, message.Email);
        return new SubmitContactResponse(message.Id, true);
    }

    private async Task<IReadOnlyList<NavigationCategoryDto>> LoadNavigationAsync(CancellationToken cancellationToken)
    {
        var categories = await db.Categories.AsNoTracking()
            .Where(c => c.ParentCategoryId == null && c.IsActive && c.IsVisible && c.ShowInNavigation)
            .OrderBy(c => c.DisplayOrder)
            .Select(c => new
            {
                c.Id,
                c.Name,
                c.Slug,
                c.ImageUrl,
                Children = c.Children
                    .Where(ch => ch.IsActive && ch.IsVisible && ch.ShowInNavigation)
                    .OrderBy(ch => ch.DisplayOrder)
                    .Select(ch => new { ch.Id, ch.Name, ch.Slug, ch.ImageUrl })
                    .ToList(),
            })
            .ToListAsync(cancellationToken);

        return categories
            .Select(c => new NavigationCategoryDto(
                c.Id,
                c.Name,
                c.Slug,
                c.ImageUrl,
                c.Children.Select(ch => new NavigationCategoryDto(ch.Id, ch.Name, ch.Slug, ch.ImageUrl, [])).ToList()))
            .ToList();
    }

    private async Task<HomepageDto> LoadHomepageAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        var heroBanners = await ActiveBanners(BannerPlacement.HomeHero, now, cancellationToken);
        var promoBanners = await ActiveBanners(BannerPlacement.HomePromo, now, cancellationToken);

        var featuredCategories = await db.Categories.AsNoTracking()
            .Where(c => c.ParentCategoryId == null && c.IsActive && c.IsVisible)
            .OrderBy(c => c.DisplayOrder)
            .Select(c => new FeaturedCategoryDto(c.Id, c.Name, c.Slug, c.ImageUrl, c.Description))
            .Take(6)
            .ToListAsync(cancellationToken);

        var regionalCollections = (await db.Categories.AsNoTracking()
            .Where(c => c.IsActive && c.IsVisible)
            .OrderBy(c => c.DisplayOrder)
            .Select(c => new FeaturedCategoryDto(c.Id, c.Name, c.Slug, c.ImageUrl, c.Description))
            .ToListAsync(cancellationToken))
            .Where(c => RegionalCategoryNameTokens.Any(token => c.Name.Contains(token, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        var baseProducts = db.Products.AsNoTracking().Published();

        return new HomepageDto(
            heroBanners,
            promoBanners,
            featuredCategories,
            await Section(baseProducts.Where(p => p.IsBestseller).OrderByDescending(p => p.PublishedAtUtc), cancellationToken),
            await Section(baseProducts.Where(p => p.IsNewArrival).OrderByDescending(p => p.PublishedAtUtc), cancellationToken),
            await Section(baseProducts.OrderByDescending(p => p.PublishedAtUtc), cancellationToken),
            await Section(baseProducts.Where(p => p.IsFeatured).OrderByDescending(p => p.PublishedAtUtc), cancellationToken),
            await Section(
                baseProducts.Where(p => p.Variants.Any(v =>
                    v.IsDefault && v.IsActive && v.DiscountPrice != null && v.DiscountPrice < v.SellingPrice))
                    .OrderByDescending(p => p.PublishedAtUtc),
                cancellationToken),
            regionalCollections,
            StorefrontContent.BrandStory,
            StorefrontContent.Testimonials);

        async Task<IReadOnlyList<ProductCardDto>> Section(IQueryable<Product> query, CancellationToken ct) =>
            await query.Take(HomepageSectionSize).ToProductCards().ToListAsync(ct);
    }

    private async Task<List<BannerDto>> ActiveBanners(BannerPlacement placement, DateTimeOffset now, CancellationToken cancellationToken) =>
        await db.Banners.AsNoTracking()
            .Where(b => b.Placement == placement && b.IsActive
                && (b.StartsAtUtc == null || b.StartsAtUtc <= now)
                && (b.EndsAtUtc == null || b.EndsAtUtc >= now))
            .OrderBy(b => b.DisplayOrder)
            .Select(b => new BannerDto(
                b.Id,
                b.Title,
                b.Subtitle,
                b.CallToActionText,
                b.LinkUrl,
                b.DesktopImageUrl,
                b.MobileImageUrl,
                b.AltText))
            .ToListAsync(cancellationToken);

    [LoggerMessage(Level = LogLevel.Information, Message = "Newsletter subscription requested for {Email}")]
    private static partial void LogNewsletterSubscription(ILogger logger, string email);

    [LoggerMessage(Level = LogLevel.Information, Message = "Contact form submitted {ContactMessageId} from {Email}")]
    private static partial void LogContactSubmitted(ILogger logger, Guid contactMessageId, string email);

    private static IQueryable<Product> ApplySort(IQueryable<Product> products, ProductListSort sort) =>
        sort switch
        {
            ProductListSort.PriceAsc => products.OrderBy(p =>
                    p.Variants.Where(v => v.IsDefault && v.IsActive)
                        .Select(v => v.DiscountPrice != null && v.DiscountPrice < v.SellingPrice ? v.DiscountPrice : v.SellingPrice)
                        .First())
                .ThenBy(p => p.Name),
            ProductListSort.PriceDesc => products.OrderByDescending(p =>
                    p.Variants.Where(v => v.IsDefault && v.IsActive)
                        .Select(v => v.DiscountPrice != null && v.DiscountPrice < v.SellingPrice ? v.DiscountPrice : v.SellingPrice)
                        .First())
                .ThenByDescending(p => p.Name),
            ProductListSort.Name => products.OrderBy(p => p.Name).ThenBy(p => p.Id),
            _ => products.OrderByDescending(p => p.PublishedAtUtc).ThenByDescending(p => p.Id),
        };

    private static IQueryable<Product> ApplyCursorFilter(
        IQueryable<Product> products,
        ProductListSort sort,
        Guid cursorId,
        DateTimeOffset cursorPublishedAt,
        string? cursorSortKey)
    {
        return sort switch
        {
            ProductListSort.PriceAsc when decimal.TryParse(cursorSortKey, NumberStyles.Number, CultureInfo.InvariantCulture, out var price) =>
                products.Where(p =>
                    p.Variants.Where(v => v.IsDefault && v.IsActive)
                        .Select(v => v.DiscountPrice != null && v.DiscountPrice < v.SellingPrice ? v.DiscountPrice : v.SellingPrice)
                        .First() > price
                    || (p.Variants.Where(v => v.IsDefault && v.IsActive)
                            .Select(v => v.DiscountPrice != null && v.DiscountPrice < v.SellingPrice ? v.DiscountPrice : v.SellingPrice)
                            .First() == price
                        && p.Id.CompareTo(cursorId) > 0)),
            ProductListSort.PriceDesc when decimal.TryParse(cursorSortKey, NumberStyles.Number, CultureInfo.InvariantCulture, out var priceDesc) =>
                products.Where(p =>
                    p.Variants.Where(v => v.IsDefault && v.IsActive)
                        .Select(v => v.DiscountPrice != null && v.DiscountPrice < v.SellingPrice ? v.DiscountPrice : v.SellingPrice)
                        .First() < priceDesc
                    || (p.Variants.Where(v => v.IsDefault && v.IsActive)
                            .Select(v => v.DiscountPrice != null && v.DiscountPrice < v.SellingPrice ? v.DiscountPrice : v.SellingPrice)
                            .First() == priceDesc
                        && p.Id.CompareTo(cursorId) < 0)),
            ProductListSort.Name when cursorSortKey is not null =>
                products.Where(p =>
                    string.Compare(p.Name, cursorSortKey, StringComparison.Ordinal) > 0
                    || (p.Name == cursorSortKey && p.Id.CompareTo(cursorId) > 0)),
            _ => products.Where(p =>
                p.PublishedAtUtc < cursorPublishedAt
                || (p.PublishedAtUtc == cursorPublishedAt && p.Id.CompareTo(cursorId) < 0)),
        };
    }

    private static string BuildNextCursor(ProductCardDto last, ProductListSort sort, DateTimeOffset publishedAt) =>
        sort switch
        {
            ProductListSort.PriceAsc => ProductListCursor.Encode(last.Id, publishedAt, last.Price.ToString(CultureInfo.InvariantCulture)),
            ProductListSort.PriceDesc => ProductListCursor.Encode(last.Id, publishedAt, last.Price.ToString(CultureInfo.InvariantCulture)),
            ProductListSort.Name => ProductListCursor.Encode(last.Id, publishedAt, last.Name),
            _ => ProductListCursor.Encode(last.Id, publishedAt),
        };
}