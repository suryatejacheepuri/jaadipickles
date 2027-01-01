using System.Text.Json;
using FluentValidation;
using FoodCommerce.Application.Admin;
using FoodCommerce.Application.Catalog;
using FoodCommerce.Application.Common;
using FoodCommerce.Domain.Catalog;
using FoodCommerce.Domain.Commerce;
using CommerceBanner = FoodCommerce.Domain.Commerce.Banner;
using FoodCommerce.Domain.Identity;
using FoodCommerce.Domain.Ordering;
using FoodCommerce.Domain.Platform;
using FoodCommerce.Infrastructure.Catalog;
using FoodCommerce.Application.Media;
using FoodCommerce.Application.Security;
using FoodCommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FoodCommerce.Infrastructure.Admin;

internal sealed partial class AdminCatalogService(
    ApplicationDbContext db,
    CatalogCacheInvalidator cache,
    IOutboxDispatcher outboxDispatcher,
    IValidator<UpsertAdminCategoryRequest> categoryValidator,
    IValidator<UpsertAdminProductRequest> productValidator,
    IValidator<UpdateVariantPriceRequest> priceValidator,
    IValidator<UpsertAdminBannerRequest> bannerValidator,
    TimeProvider timeProvider,
    IOptions<MediaOptions> mediaOptions) : IAdminCatalogService
{
    private string CanonicalCatalogMediaUrl(string url)
    {
        var trimmed = url.Trim();
        return MediaUrlRules.TryGetCatalogBlobName(trimmed, mediaOptions.Value, out var blobName)
            ? blobName
            : trimmed;
    }

    public async Task<AdminDashboardDto> GetDashboardAsync(DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var periodStart = StartOfUtcDay(from);
        var periodEndExclusive = StartOfUtcDay(to.AddDays(1));

        var ordersInPeriod = db.Orders.Where(o =>
            o.PlacedAtUtc >= periodStart && o.PlacedAtUtc < periodEndExclusive);

        var totalOrders = await ordersInPeriod.CountAsync(cancellationToken);
        var revenue = await ordersInPeriod
            .Where(o => o.PaymentStatus == PaymentStatus.Paid)
            .SumAsync(o => o.GrandTotal, cancellationToken);
        var customers = await ordersInPeriod
            .Where(o => o.Status != OrderStatus.Cancelled)
            .Select(o => o.UserId)
            .Distinct()
            .CountAsync(cancellationToken);
        var products = await db.Products.CountAsync(p => p.Status != ProductStatus.Archived, cancellationToken);
        var pending = await ordersInPeriod.CountAsync(o => o.Status == OrderStatus.PendingPayment, cancellationToken);

        var lowStock = await db.ProductVariants.AsNoTracking()
            .Where(v => v.IsActive && v.Inventory != null && v.Inventory.TrackInventory
                && v.Inventory.QuantityOnHand - v.Inventory.QuantityReserved <= v.Inventory.LowStockThreshold)
            .OrderBy(v => v.Inventory!.QuantityOnHand - v.Inventory.QuantityReserved)
            .Take(10)
            .Select(v => new AdminLowStockVariantDto(
                v.Id,
                v.ProductId,
                v.Product.Name,
                v.Name,
                v.Sku,
                v.Inventory!.QuantityOnHand - v.Inventory.QuantityReserved,
                v.Inventory.LowStockThreshold))
            .ToListAsync(cancellationToken);

        var recentRows = await ordersInPeriod.AsNoTracking()
            .OrderByDescending(o => o.PlacedAtUtc)
            .Take(8)
            .Select(o => new { o.Id, o.OrderNumber, o.Status, o.PaymentStatus, o.GrandTotal, o.PlacedAtUtc })
            .ToListAsync(cancellationToken);
        var recent = recentRows
            .Select(o => new AdminRecentOrderDto(
                o.Id,
                o.OrderNumber,
                o.Status.ToString(),
                o.PaymentStatus.ToString(),
                o.GrandTotal,
                o.PlacedAtUtc))
            .ToList();

        var bestsellerRows = await db.Orders.AsNoTracking()
            .Where(o => o.PaymentStatus == PaymentStatus.Paid
                && o.PlacedAtUtc >= periodStart
                && o.PlacedAtUtc < periodEndExclusive)
            .SelectMany(o => o.Items)
            .GroupBy(i => new { i.ProductId, i.Product.Name, i.Product.Slug })
            .Select(g => new { g.Key.ProductId, g.Key.Name, g.Key.Slug, Units = g.Sum(i => i.Quantity) })
            .OrderByDescending(x => x.Units)
            .Take(6)
            .ToListAsync(cancellationToken);
        var bestsellers = bestsellerRows
            .Select(b => new AdminBestsellerDto(b.ProductId, b.Name, b.Slug, b.Units))
            .ToList();

        return new AdminDashboardDto(
            from,
            to,
            totalOrders,
            revenue,
            customers,
            products,
            pending,
            lowStock.Count,
            lowStock,
            recent,
            bestsellers);
    }

    private static DateTimeOffset StartOfUtcDay(DateOnly date) =>
        new(date.Year, date.Month, date.Day, 0, 0, 0, TimeSpan.Zero);

    public async Task<IReadOnlyList<AdminCategoryListItemDto>> ListCategoriesAsync(CancellationToken cancellationToken) =>
        await db.Categories.AsNoTracking()
            .OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
            .Select(c => new AdminCategoryListItemDto(
                c.Id,
                c.Name,
                c.Slug,
                c.ParentCategoryId,
                c.ParentCategory != null ? c.ParentCategory.Name : null,
                c.DisplayOrder,
                c.IsActive,
                c.IsVisible,
                c.ShowInNavigation,
                c.ImageUrl))
            .ToListAsync(cancellationToken);

    public async Task<Result<AdminCategoryDetailDto>> GetCategoryAsync(Guid id, CancellationToken cancellationToken) =>
        await MapCategoryAsync(id, cancellationToken);

    public async Task<Result<AdminCategoryDetailDto>> CreateCategoryAsync(
        UpsertAdminCategoryRequest request,
        Guid actorUserId,
        ClientContext client,
        CancellationToken cancellationToken)
    {
        if (await ValidateAsync(categoryValidator, request, cancellationToken) is { } err)
        {
            return err;
        }

        var slug = string.IsNullOrWhiteSpace(request.Slug) ? CatalogSlug.FromName(request.Name) : CatalogSlug.Normalize(request.Slug!);
        if (await db.Categories.AnyAsync(c => c.Slug == slug, cancellationToken))
        {
            return Error.Conflict(AdminErrorCodes.CategorySlugTaken, "A category with this slug already exists.", "slug");
        }

        if (request.ParentCategoryId is { } parentId && !await db.Categories.AnyAsync(c => c.Id == parentId, cancellationToken))
        {
            return new Error(AdminErrorCodes.CategoryNotFound, "Parent category not found.", ErrorType.Validation);
        }

        var now = timeProvider.GetUtcNow();
        var category = new Category
        {
            Name = request.Name.Trim(),
            Slug = slug,
            Description = request.Description,
            ParentCategoryId = request.ParentCategoryId,
            DisplayOrder = request.DisplayOrder,
            IsActive = request.IsActive,
            IsVisible = request.IsVisible,
            ShowInNavigation = request.ShowInNavigation,
            ImageUrl = request.ImageUrl,
            BannerImageUrl = request.BannerImageUrl,
            SeoTitle = request.SeoTitle,
            SeoDescription = request.SeoDescription,
            SeoKeywords = request.SeoKeywords,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };
        var images = request.Images ?? [];
        if (images.Count > 0)
        {
            SyncCategoryImages(category, images, now);
            ApplyLegacyCategoryUrls(category);
        }

        db.Categories.Add(category);
        Audit(AuditActions.CategoryCreated, actorUserId, nameof(Category), category.Id, client, now, new { category.Name, category.Slug });
        await db.SaveChangesAsync(cancellationToken);
        cache.InvalidateAll();
        return await MapCategoryAsync(category.Id, cancellationToken);
    }

    public async Task<Result<AdminCategoryDetailDto>> UpdateCategoryAsync(
        Guid id,
        UpsertAdminCategoryRequest request,
        Guid actorUserId,
        ClientContext client,
        CancellationToken cancellationToken)
    {
        if (await ValidateAsync(categoryValidator, request, cancellationToken) is { } err)
        {
            return err;
        }

        var category = await db.Categories.Include(c => c.Images).SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return new Error(AdminErrorCodes.CategoryNotFound, "Category not found.", ErrorType.NotFound);
        }

        var slug = string.IsNullOrWhiteSpace(request.Slug) ? CatalogSlug.FromName(request.Name) : CatalogSlug.Normalize(request.Slug!);
        if (await db.Categories.AnyAsync(c => c.Slug == slug && c.Id != id, cancellationToken))
        {
            return Error.Conflict(AdminErrorCodes.CategorySlugTaken, "A category with this slug already exists.", "slug");
        }

        var now = timeProvider.GetUtcNow();
        category.Name = request.Name.Trim();
        category.Slug = slug;
        category.Description = request.Description;
        category.ParentCategoryId = request.ParentCategoryId;
        category.DisplayOrder = request.DisplayOrder;
        category.IsActive = request.IsActive;
        category.IsVisible = request.IsVisible;
        category.ShowInNavigation = request.ShowInNavigation;
        category.ImageUrl = request.ImageUrl;
        category.BannerImageUrl = request.BannerImageUrl;
        category.SeoTitle = request.SeoTitle;
        category.SeoDescription = request.SeoDescription;
        category.SeoKeywords = request.SeoKeywords;
        category.UpdatedAtUtc = now;
        var images = request.Images ?? [];
        if (images.Count > 0)
        {
            SyncCategoryImages(category, images, now);
            ApplyLegacyCategoryUrls(category);
        }

        Audit(AuditActions.CategoryUpdated, actorUserId, nameof(Category), category.Id, client, now, new { category.Name, category.Slug });
        EnqueueCategoryVisibility(category, client, now);
        await db.SaveChangesAsync(cancellationToken);
        cache.InvalidateAll();
        await outboxDispatcher.DispatchPendingAsync(cancellationToken);
        return await MapCategoryAsync(category.Id, cancellationToken);
    }

    public async Task<Result> DeactivateCategoryAsync(Guid id, Guid actorUserId, ClientContext client, CancellationToken cancellationToken)
    {
        var category = await db.Categories.SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return new Error(AdminErrorCodes.CategoryNotFound, "Category not found.", ErrorType.NotFound);
        }

        var hasActiveProducts = await db.Products.AnyAsync(
            p => (p.CategoryId == id || p.SubcategoryId == id) && p.Status != ProductStatus.Archived,
            cancellationToken);
        if (hasActiveProducts)
        {
            return new Error(AdminErrorCodes.CategoryHasProducts, "Cannot deactivate a category that still has active products. Archive or move them first.", ErrorType.Conflict);
        }

        var now = timeProvider.GetUtcNow();
        category.IsActive = false;
        category.IsVisible = false;
        category.ShowInNavigation = false;
        category.UpdatedAtUtc = now;
        Audit(AuditActions.CategoryDeactivated, actorUserId, nameof(Category), category.Id, client, now);
        EnqueueCategoryVisibility(category, client, now);
        await db.SaveChangesAsync(cancellationToken);
        cache.InvalidateAll();
        await outboxDispatcher.DispatchPendingAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<UpdateVariantPriceResponse>> UpdateVariantPriceAsync(
        Guid variantId,
        UpdateVariantPriceRequest request,
        Guid actorUserId,
        ClientContext client,
        CancellationToken cancellationToken)
    {
        if (await ValidateAsync(priceValidator, request, cancellationToken) is { } err)
        {
            return err;
        }

        var variant = await db.ProductVariants
            .Include(v => v.Product)
            .Include(v => v.Inventory)
            .SingleOrDefaultAsync(v => v.Id == variantId, cancellationToken);
        if (variant is null)
        {
            return new Error(AdminErrorCodes.VariantNotFound, "Variant not found.", ErrorType.NotFound);
        }

        if (request.RowVersion.Length > 0 && !variant.RowVersion.SequenceEqual(request.RowVersion))
        {
            return new Error(AdminErrorCodes.ConcurrencyConflict, "This variant was updated elsewhere. Refresh and try again.", ErrorType.Conflict);
        }

        var priceError = VariantPriceRules.Validate(request.BasePrice, request.SellingPrice, request.DiscountPrice);
        if (priceError is not null)
        {
            return priceError;
        }

        var unchanged = variant.BasePrice == request.BasePrice
            && variant.SellingPrice == request.SellingPrice
            && variant.DiscountPrice == request.DiscountPrice;
        if (unchanged)
        {
            return new UpdateVariantPriceResponse(variant.Id, variant.PriceVersion, variant.EffectivePrice, timeProvider.GetUtcNow());
        }

        var now = timeProvider.GetUtcNow();
        var history = new PriceHistory
        {
            VariantId = variant.Id,
            OldBasePrice = variant.BasePrice,
            NewBasePrice = request.BasePrice,
            OldSellingPrice = variant.SellingPrice,
            NewSellingPrice = request.SellingPrice,
            OldDiscountPrice = variant.DiscountPrice,
            NewDiscountPrice = request.DiscountPrice,
            PriceVersion = variant.PriceVersion + 1,
            ChangedByUserId = actorUserId,
            Reason = request.Reason,
            ChangedAtUtc = now,
        };

        variant.BasePrice = request.BasePrice;
        variant.SellingPrice = request.SellingPrice;
        variant.DiscountPrice = request.DiscountPrice;
        variant.PriceVersion = history.PriceVersion;
        variant.UpdatedAtUtc = now;

        db.PriceHistory.Add(history);

        var realtime = new PriceChangedRealtimeEvent(
            variant.Id,
            variant.ProductId,
            variant.Product.Slug,
            variant.PriceVersion,
            variant.EffectivePrice,
            variant.Currency);

        db.OutboxMessages.Add(new OutboxMessage
        {
            Id = Guid.NewGuid(),
            Type = OutboxEventTypes.PriceChanged,
            PayloadJson = JsonSerializer.Serialize(realtime),
            CorrelationId = client.CorrelationId,
            OccurredAtUtc = now,
        });

        Audit(
            AuditActions.VariantPriceChanged,
            actorUserId,
            nameof(ProductVariant),
            variant.Id,
            client,
            now,
            new
            {
                variant.ProductId,
                history.OldSellingPrice,
                history.NewSellingPrice,
                history.OldDiscountPrice,
                history.NewDiscountPrice,
                variant.PriceVersion,
            });

        await db.SaveChangesAsync(cancellationToken);
        cache.InvalidateAll();
        await outboxDispatcher.DispatchPendingAsync(cancellationToken);

        return new UpdateVariantPriceResponse(variant.Id, variant.PriceVersion, variant.EffectivePrice, now);
    }

    public async Task<IReadOnlyList<PriceHistoryEntryDto>> GetVariantPriceHistoryAsync(Guid variantId, CancellationToken cancellationToken) =>
        await db.PriceHistory.AsNoTracking()
            .Where(h => h.VariantId == variantId)
            .OrderByDescending(h => h.ChangedAtUtc)
            .Select(h => new PriceHistoryEntryDto(
                h.Id,
                h.OldSellingPrice,
                h.NewSellingPrice,
                h.OldDiscountPrice,
                h.NewDiscountPrice,
                h.PriceVersion,
                h.ChangedByUserId,
                h.Reason,
                h.ChangedAtUtc))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AdminBannerDto>> ListBannersAsync(CancellationToken cancellationToken) =>
        await db.Banners.AsNoTracking()
            .OrderBy(b => b.Placement).ThenBy(b => b.DisplayOrder)
            .Select(b => new AdminBannerDto(
                b.Id,
                b.Placement,
                b.Title,
                b.Subtitle,
                b.CallToActionText,
                b.LinkUrl,
                b.DesktopImageUrl,
                b.MobileImageUrl,
                b.AltText,
                b.CategoryId,
                b.DisplayOrder,
                b.StartsAtUtc,
                b.EndsAtUtc,
                b.IsActive))
            .ToListAsync(cancellationToken);

    public async Task<Result<AdminBannerDto>> CreateBannerAsync(
        UpsertAdminBannerRequest request,
        Guid actorUserId,
        ClientContext client,
        CancellationToken cancellationToken)
    {
        if (await ValidateAsync(bannerValidator, request, cancellationToken) is { } err)
        {
            return err;
        }

        var now = timeProvider.GetUtcNow();
        var banner = MapToBanner(new CommerceBanner(), request, now);
        db.Banners.Add(banner);
        Audit(AuditActions.BannerCreated, actorUserId, nameof(Banner), banner.Id, client, now, new { banner.Title });
        EnqueueBannerChanged(banner, client, now);
        await db.SaveChangesAsync(cancellationToken);
        cache.InvalidateHomepage();
        await outboxDispatcher.DispatchPendingAsync(cancellationToken);
        var created = await db.Banners.AsNoTracking().SingleAsync(b => b.Id == banner.Id, cancellationToken);
        return MapBanner(created);
    }

    public async Task<Result<AdminBannerDto>> UpdateBannerAsync(
        Guid id,
        UpsertAdminBannerRequest request,
        Guid actorUserId,
        ClientContext client,
        CancellationToken cancellationToken)
    {
        if (await ValidateAsync(bannerValidator, request, cancellationToken) is { } err)
        {
            return err;
        }

        var banner = await db.Banners.SingleOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (banner is null)
        {
            return new Error(AdminErrorCodes.BannerNotFound, "Banner not found.", ErrorType.NotFound);
        }

        var now = timeProvider.GetUtcNow();
        MapToBanner(banner, request, now);
        Audit(AuditActions.BannerUpdated, actorUserId, nameof(Banner), banner.Id, client, now, new { banner.Title });
        EnqueueBannerChanged(banner, client, now);
        await db.SaveChangesAsync(cancellationToken);
        cache.InvalidateHomepage();
        await outboxDispatcher.DispatchPendingAsync(cancellationToken);
        var updated = await db.Banners.AsNoTracking().SingleAsync(b => b.Id == id, cancellationToken);
        return MapBanner(updated);
    }

    public async Task<Result> DeleteBannerAsync(
        Guid id,
        Guid actorUserId,
        ClientContext client,
        CancellationToken cancellationToken)
    {
        var banner = await db.Banners.SingleOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (banner is null)
        {
            return new Error(AdminErrorCodes.BannerNotFound, "Banner not found.", ErrorType.NotFound);
        }

        var now = timeProvider.GetUtcNow();
        db.Banners.Remove(banner);
        Audit(AuditActions.BannerDeleted, actorUserId, nameof(Banner), banner.Id, client, now, new { banner.Title });
        EnqueueBannerChanged(banner, client, now);
        await db.SaveChangesAsync(cancellationToken);
        cache.InvalidateHomepage();
        await outboxDispatcher.DispatchPendingAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<IReadOnlyList<AttributeDefinitionDto>> ListAttributeDefinitionsAsync(CancellationToken cancellationToken) =>
        await db.AttributeDefinitions.AsNoTracking()
            .Where(a => a.IsActive)
            .OrderBy(a => a.DisplayOrder)
            .Select(a => new AttributeDefinitionDto(a.Id, a.Code, a.Name, a.Group, a.DataType, a.Unit, a.IsVisibleOnProductPage))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AdminTaxClassDto>> ListTaxClassesAsync(CancellationToken cancellationToken) =>
        await db.TaxClasses.AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.Name)
            .Select(t => new AdminTaxClassDto(t.Id, t.Code, t.Name, t.RatePercent))
            .ToListAsync(cancellationToken);

    private async Task<Result<AdminCategoryDetailDto>> MapCategoryAsync(Guid id, CancellationToken cancellationToken)
    {
        var category = await db.Categories.AsNoTracking()
            .Include(c => c.Images)
            .SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            return new Error(AdminErrorCodes.CategoryNotFound, "Category not found.", ErrorType.NotFound);
        }

        var images = category.Images
            .OrderBy(i => i.DisplayOrder)
            .Select(i => new AdminCategoryImageDto(i.Id, i.Url, i.AltText, i.Width, i.Height, i.DisplayOrder, i.IsPrimary, i.IsBanner))
            .ToList();
        return new AdminCategoryDetailDto(
            category.Id,
            category.Name,
            category.Slug,
            category.Description,
            category.ParentCategoryId,
            category.DisplayOrder,
            category.IsActive,
            category.IsVisible,
            category.ShowInNavigation,
            category.ImageUrl,
            category.BannerImageUrl,
            category.SeoTitle,
            category.SeoDescription,
            category.SeoKeywords,
            images);
    }

    private CommerceBanner MapToBanner(CommerceBanner banner, UpsertAdminBannerRequest request, DateTimeOffset now)
    {
        banner.Placement = request.Placement;
        banner.Title = request.Title.Trim();
        banner.Subtitle = request.Subtitle;
        banner.CallToActionText = request.CallToActionText;
        banner.LinkUrl = request.LinkUrl;
        banner.DesktopImageUrl = CanonicalCatalogMediaUrl(request.DesktopImageUrl);
        banner.MobileImageUrl = string.IsNullOrWhiteSpace(request.MobileImageUrl)
            ? request.MobileImageUrl
            : CanonicalCatalogMediaUrl(request.MobileImageUrl);
        banner.AltText = request.AltText.Trim();
        banner.CategoryId = request.CategoryId;
        banner.DisplayOrder = request.DisplayOrder;
        banner.StartsAtUtc = request.StartsAtUtc;
        banner.EndsAtUtc = request.EndsAtUtc;
        banner.IsActive = request.IsActive;
        if (banner.CreatedAtUtc == default)
        {
            banner.CreatedAtUtc = now;
        }

        banner.UpdatedAtUtc = now;
        return banner;
    }

    private static AdminBannerDto MapBanner(CommerceBanner b) => new(
        b.Id,
        b.Placement,
        b.Title,
        b.Subtitle,
        b.CallToActionText,
        b.LinkUrl,
        b.DesktopImageUrl,
        b.MobileImageUrl,
        b.AltText,
        b.CategoryId,
        b.DisplayOrder,
        b.StartsAtUtc,
        b.EndsAtUtc,
        b.IsActive);

    private void Audit(string action, Guid actorUserId, string entityType, Guid entityId, ClientContext client, DateTimeOffset now, object? details = null) =>
        db.AuditLogs.Add(new AuditLog
        {
            Action = action,
            UserId = actorUserId,
            EntityType = entityType,
            EntityId = entityId.ToString(),
            NewValuesJson = details is null ? null : JsonSerializer.Serialize(details),
            IpAddress = client.IpAddress,
            UserAgent = client.UserAgent is { Length: > 512 } ua ? ua[..512] : client.UserAgent,
            CorrelationId = client.CorrelationId,
            OccurredAtUtc = now,
        });

    private void EnqueueCategoryVisibility(Category category, ClientContext client, DateTimeOffset now)
    {
        var evt = new CategoryVisibilityRealtimeEvent(
            category.Id,
            category.Slug,
            category.IsVisible,
            category.IsActive,
            category.ShowInNavigation);
        OutboxWriter.Enqueue(db, OutboxEventTypes.CategoryVisibilityChanged, evt, client, now);
    }

    private void EnqueueBannerChanged(CommerceBanner banner, ClientContext client, DateTimeOffset now)
    {
        var evt = new BannerChangedRealtimeEvent(banner.Id, banner.Placement.ToString(), banner.IsActive);
        OutboxWriter.Enqueue(db, OutboxEventTypes.BannerChanged, evt, client, now);
    }

    private static async Task<Error?> ValidateAsync<T>(IValidator<T> validator, T instance, CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(instance, cancellationToken);
        if (result.IsValid)
        {
            return null;
        }

        var errors = result.Errors
            .GroupBy(e => JsonNamingPolicy.CamelCase.ConvertName(e.PropertyName))
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray());
        return Error.Validation(errors);
    }
}