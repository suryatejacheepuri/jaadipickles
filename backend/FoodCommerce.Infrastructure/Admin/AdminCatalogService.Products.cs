using FoodCommerce.Application.Admin;
using FoodCommerce.Application.Catalog;
using FoodCommerce.Application.Common;
using FoodCommerce.Domain.Catalog;
using FoodCommerce.Domain.Platform;
using FoodCommerce.Infrastructure.Catalog;
using FoodCommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FoodCommerce.Infrastructure.Admin;

internal sealed partial class AdminCatalogService
{
    public async Task<IReadOnlyList<AdminProductInventoryExportRowDto>> ExportProductInventoryAsync(CancellationToken cancellationToken) =>
        await db.ProductVariants.AsNoTracking()
            .Where(v => v.IsActive && v.Product.Status != ProductStatus.Archived)
            .OrderBy(v => v.Product.Name)
            .ThenBy(v => v.NetWeightGrams ?? int.MaxValue)
            .ThenBy(v => v.DisplayOrder)
            .Select(v => new AdminProductInventoryExportRowDto(
                v.Product.Name,
                v.Product.Category.Name,
                v.Name,
                v.NetWeightGrams,
                v.Sku,
                v.SellingPrice,
                v.DiscountPrice,
                v.DiscountPrice != null && v.DiscountPrice < v.SellingPrice ? v.DiscountPrice.Value : v.SellingPrice,
                v.Inventory != null && v.Inventory.TrackInventory,
                v.Inventory != null ? v.Inventory.QuantityOnHand : 0,
                v.Inventory != null ? v.Inventory.QuantityReserved : 0))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<AdminProductListItemDto>> ListProductsAsync(CancellationToken cancellationToken) =>
        await db.Products.AsNoTracking()
            .Where(p => p.Status != ProductStatus.Archived)
            .OrderByDescending(p => p.UpdatedAtUtc)
            .Select(p => new AdminProductListItemDto(
                p.Id,
                p.Name,
                p.Slug,
                p.Category.Name,
                p.Status.ToString(),
                p.IsFeatured,
                p.IsBestseller,
                p.Variants.Where(v => v.IsDefault && v.IsActive)
                    .Select(v => v.DiscountPrice != null && v.DiscountPrice < v.SellingPrice ? v.DiscountPrice.Value : v.SellingPrice)
                    .First(),
                p.Variants.Where(v => v.IsDefault && v.IsActive)
                    .Select(v => v.Inventory == null || !v.Inventory.TrackInventory || v.Inventory.QuantityOnHand - v.Inventory.QuantityReserved > 0)
                    .First(),
                p.PublishedAtUtc))
            .ToListAsync(cancellationToken);

    public async Task<Result<AdminProductDetailDto>> GetProductAsync(Guid id, CancellationToken cancellationToken) =>
        await MapProductAsync(id, cancellationToken);

    public async Task<Result<AdminProductDetailDto>> CreateProductAsync(
        UpsertAdminProductRequest request,
        Guid actorUserId,
        ClientContext client,
        CancellationToken cancellationToken)
    {
        if (await ValidateAsync(productValidator, request, cancellationToken) is { } err)
        {
            return err;
        }

        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId, cancellationToken))
        {
            return new Error(AdminErrorCodes.CategoryNotFound, "Category not found.", ErrorType.Validation);
        }

        if (request.TaxClassId is { } taxId && !await db.TaxClasses.AnyAsync(t => t.Id == taxId, cancellationToken))
        {
            return new Error(AdminErrorCodes.TaxClassNotFound, "Tax class not found.", ErrorType.Validation);
        }

        var slug = string.IsNullOrWhiteSpace(request.Slug) ? CatalogSlug.FromName(request.Name) : CatalogSlug.Normalize(request.Slug!);
        if (await db.Products.AnyAsync(p => p.Slug == slug, cancellationToken))
        {
            return Error.Conflict(AdminErrorCodes.ProductSlugTaken, "A product with this slug already exists.", "slug");
        }

        foreach (var sku in request.Variants.Select(v => v.Sku.Trim().ToUpperInvariant()))
        {
            if (await db.ProductVariants.AnyAsync(v => v.Sku == sku, cancellationToken))
            {
                return Error.Conflict(AdminErrorCodes.SkuTaken, $"SKU '{sku}' is already in use.", "sku");
            }
        }

        var now = timeProvider.GetUtcNow();
        var product = new Product
        {
            Name = request.Name.Trim(),
            Slug = slug,
            ShortDescription = request.ShortDescription,
            Description = request.Description,
            CategoryId = request.CategoryId,
            SubcategoryId = request.SubcategoryId,
            TaxClassId = request.TaxClassId,
            Status = request.Status,
            IsFeatured = request.IsFeatured,
            IsBestseller = request.IsBestseller,
            IsNewArrival = request.IsNewArrival,
            SeoTitle = request.SeoTitle,
            SeoDescription = request.SeoDescription,
            SeoKeywords = request.SeoKeywords,
            PublishedAtUtc = request.Status == ProductStatus.Published ? now : null,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };

        ApplyVariants(product, request.Variants, now, isCreate: true);
        ApplyImages(product, request.Images, now);
        await ApplyAttributesAsync(product, request.Attributes, cancellationToken);

        db.Products.Add(product);
        Audit(AuditActions.ProductCreated, actorUserId, nameof(Product), product.Id, client, now, new { product.Name, product.Slug });
        await db.SaveChangesAsync(cancellationToken);
        cache.InvalidateAll();
        return await MapProductAsync(product.Id, cancellationToken);
    }

    public async Task<Result<AdminProductDetailDto>> UpdateProductAsync(
        Guid id,
        UpsertAdminProductRequest request,
        Guid actorUserId,
        ClientContext client,
        CancellationToken cancellationToken)
    {
        if (await ValidateAsync(productValidator, request, cancellationToken) is { } err)
        {
            return err;
        }

        var product = await db.Products
            .Include(p => p.Variants).ThenInclude(v => v.Inventory)
            .Include(p => p.Images)
            .Include(p => p.Attributes)
            .SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null)
        {
            return new Error(AdminErrorCodes.ProductNotFound, "Product not found.", ErrorType.NotFound);
        }

        if (request.RowVersion is { Length: > 0 } rv && !product.RowVersion.SequenceEqual(rv))
        {
            return new Error(AdminErrorCodes.ConcurrencyConflict, "This product was updated elsewhere. Refresh and try again.", ErrorType.Conflict);
        }

        var slug = string.IsNullOrWhiteSpace(request.Slug) ? CatalogSlug.FromName(request.Name) : CatalogSlug.Normalize(request.Slug!);
        if (await db.Products.AnyAsync(p => p.Slug == slug && p.Id != id, cancellationToken))
        {
            return Error.Conflict(AdminErrorCodes.ProductSlugTaken, "A product with this slug already exists.", "slug");
        }

        foreach (var v in request.Variants)
        {
            var sku = v.Sku.Trim();
            if (await db.ProductVariants.AnyAsync(x => x.Sku == sku && (v.Id == null || x.Id != v.Id), cancellationToken))
            {
                return Error.Conflict(AdminErrorCodes.SkuTaken, $"SKU '{sku}' is already in use.", "sku");
            }
        }

        var now = timeProvider.GetUtcNow();
        var wasPublished = product.Status == ProductStatus.Published;
        product.Name = request.Name.Trim();
        product.Slug = slug;
        product.ShortDescription = request.ShortDescription;
        product.Description = request.Description;
        product.CategoryId = request.CategoryId;
        product.SubcategoryId = request.SubcategoryId;
        product.TaxClassId = request.TaxClassId;
        product.Status = request.Status;
        product.IsFeatured = request.IsFeatured;
        product.IsBestseller = request.IsBestseller;
        product.IsNewArrival = request.IsNewArrival;
        product.SeoTitle = request.SeoTitle;
        product.SeoDescription = request.SeoDescription;
        product.SeoKeywords = request.SeoKeywords;
        if (request.Status == ProductStatus.Published && product.PublishedAtUtc is null)
        {
            product.PublishedAtUtc = now;
        }
        else if (request.Status != ProductStatus.Published && wasPublished)
        {
            product.PublishedAtUtc ??= now;
        }

        product.UpdatedAtUtc = now;
        SyncVariants(product, request.Variants, now);
        SyncImages(product, request.Images, now);
        product.Attributes.Clear();
        await ApplyAttributesAsync(product, request.Attributes, cancellationToken);

        Audit(AuditActions.ProductUpdated, actorUserId, nameof(Product), product.Id, client, now, new { product.Name, product.Slug, product.Status });
        if (wasPublished != (product.Status == ProductStatus.Published))
        {
            EnqueueProductAvailability(product, client, now);
        }

        await db.SaveChangesAsync(cancellationToken);
        cache.InvalidateAll();
        if (wasPublished != (product.Status == ProductStatus.Published))
        {
            await outboxDispatcher.DispatchPendingAsync(cancellationToken);
        }

        return await MapProductAsync(product.Id, cancellationToken);
    }

    public async Task<Result> ArchiveProductAsync(Guid id, Guid actorUserId, ClientContext client, CancellationToken cancellationToken)
    {
        var product = await db.Products
            .Include(p => p.Variants)
            .ThenInclude(v => v.Inventory)
            .SingleOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null)
        {
            return new Error(AdminErrorCodes.ProductNotFound, "Product not found.", ErrorType.NotFound);
        }

        var now = timeProvider.GetUtcNow();
        product.Status = ProductStatus.Archived;
        product.UpdatedAtUtc = now;
        Audit(AuditActions.ProductArchived, actorUserId, nameof(Product), product.Id, client, now);
        EnqueueProductAvailability(product, client, now);
        await db.SaveChangesAsync(cancellationToken);
        cache.InvalidateAll();
        await outboxDispatcher.DispatchPendingAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result<AdminVariantDto>> AdjustVariantInventoryAsync(
        Guid variantId,
        AdjustVariantInventoryRequest request,
        Guid actorUserId,
        ClientContext client,
        CancellationToken cancellationToken)
    {
        var variant = await db.ProductVariants
            .Include(v => v.Inventory)
            .Include(v => v.Product)
            .SingleOrDefaultAsync(v => v.Id == variantId, cancellationToken);
        if (variant is null)
        {
            return new Error(AdminErrorCodes.VariantNotFound, "Variant not found.", ErrorType.NotFound);
        }

        if (variant.Inventory is null)
        {
            variant.Inventory = new Inventory { VariantId = variant.Id, UpdatedAtUtc = timeProvider.GetUtcNow() };
            db.Inventory.Add(variant.Inventory);
        }

        if (variant.Inventory.RowVersion.Length > 0)
        {
            if (request.RowVersion is not { Length: > 0 })
            {
                return new Error(AdminErrorCodes.InvalidInventory, "Inventory row version is required.", ErrorType.Validation);
            }

            if (!variant.Inventory.RowVersion.SequenceEqual(request.RowVersion))
            {
                return new Error(AdminErrorCodes.ConcurrencyConflict, "Inventory was updated elsewhere. Refresh and try again.", ErrorType.Conflict);
            }
        }

        if (request.QuantityOnHand < variant.Inventory.QuantityReserved)
        {
            return new Error(AdminErrorCodes.InvalidPrices, "On-hand quantity cannot be less than reserved units.", ErrorType.Validation);
        }

        var now = timeProvider.GetUtcNow();
        variant.Inventory.QuantityOnHand = request.QuantityOnHand;
        variant.Inventory.LowStockThreshold = request.LowStockThreshold;
        variant.Inventory.TrackInventory = request.TrackInventory;
        variant.Inventory.UpdatedAtUtc = now;
        variant.UpdatedAtUtc = now;
        Audit(AuditActions.VariantInventoryAdjusted, actorUserId, nameof(ProductVariant), variant.Id, client, now, new { request.QuantityOnHand, request.Reason });

        var available = variant.Inventory!.QuantityOnHand - variant.Inventory.QuantityReserved;
        var inStock = !variant.Inventory.TrackInventory || available > 0;
        var inventoryEvt = new InventoryChangedRealtimeEvent(
            variant.Id,
            variant.ProductId,
            variant.Product.Slug,
            Math.Max(0, available),
            inStock);
        OutboxWriter.Enqueue(db, OutboxEventTypes.InventoryChanged, inventoryEvt, client, now);

        await db.SaveChangesAsync(cancellationToken);
        cache.InvalidateAll();
        await outboxDispatcher.DispatchPendingAsync(cancellationToken);
        return await MapVariantAsync(variant.Id, cancellationToken);
    }

    private void EnqueueProductAvailability(Product product, ClientContext client, DateTimeOffset now)
    {
        var inStock = product.Variants.Any(v =>
            v.IsActive
            && (v.Inventory == null || !v.Inventory.TrackInventory || v.Inventory.QuantityOnHand - v.Inventory.QuantityReserved > 0));
        var evt = new ProductAvailabilityRealtimeEvent(
            product.Id,
            product.Slug,
            product.Status == ProductStatus.Published,
            inStock);
        OutboxWriter.Enqueue(db, OutboxEventTypes.ProductAvailabilityChanged, evt, client, now);
    }

    private async Task<Result<AdminProductDetailDto>> MapProductAsync(Guid id, CancellationToken cancellationToken)
    {
        var product = await db.Products.AsNoTracking()
            .Where(p => p.Id == id)
            .Select(p => new AdminProductDetailDto(
                p.Id,
                p.Name,
                p.Slug,
                p.ShortDescription,
                p.Description,
                p.CategoryId,
                p.SubcategoryId,
                p.TaxClassId,
                p.Status,
                p.IsFeatured,
                p.IsBestseller,
                p.IsNewArrival,
                p.SeoTitle,
                p.SeoDescription,
                p.SeoKeywords,
                p.RowVersion,
                p.Variants.OrderBy(v => v.NetWeightGrams ?? int.MaxValue).ThenBy(v => v.DisplayOrder)
                    .Select(v => new AdminVariantDto(
                        v.Id,
                        v.Sku,
                        v.Name,
                        v.PackageSize,
                        v.NetWeightGrams,
                        v.BasePrice,
                        v.SellingPrice,
                        v.DiscountPrice,
                        v.IsDefault,
                        v.IsActive,
                        v.DisplayOrder,
                        v.PriceVersion,
                        v.RowVersion,
                        v.Inventory == null
                            ? new AdminInventoryDto(0, 0, 5, false, Array.Empty<byte>())
                            : new AdminInventoryDto(
                                v.Inventory.QuantityOnHand,
                                v.Inventory.QuantityReserved,
                                v.Inventory.LowStockThreshold,
                                v.Inventory.TrackInventory,
                                v.Inventory.RowVersion)))
                    .ToList(),
                p.Images.OrderBy(i => i.DisplayOrder)
                    .Select(i => new AdminProductImageDto(i.Id, i.Url, i.AltText, i.Width, i.Height, i.DisplayOrder, i.IsPrimary, i.VariantId))
                    .ToList(),
                p.Attributes.Select(a => new AdminProductAttributeValueDto(a.AttributeDefinitionId, a.AttributeDefinition.Code, a.AttributeDefinition.Name, a.Value))
                    .ToList()))
            .SingleOrDefaultAsync(cancellationToken);
        return product is null
            ? new Error(AdminErrorCodes.ProductNotFound, "Product not found.", ErrorType.NotFound)
            : product;
    }

    private async Task<Result<AdminVariantDto>> MapVariantAsync(Guid id, CancellationToken cancellationToken)
    {
        var variant = await db.ProductVariants.AsNoTracking()
            .Where(v => v.Id == id)
            .Select(v => new AdminVariantDto(
                v.Id,
                v.Sku,
                v.Name,
                v.PackageSize,
                v.NetWeightGrams,
                v.BasePrice,
                v.SellingPrice,
                v.DiscountPrice,
                v.IsDefault,
                v.IsActive,
                v.DisplayOrder,
                v.PriceVersion,
                v.RowVersion,
                v.Inventory == null
                    ? new AdminInventoryDto(0, 0, 5, false, Array.Empty<byte>())
                    : new AdminInventoryDto(
                        v.Inventory.QuantityOnHand,
                        v.Inventory.QuantityReserved,
                        v.Inventory.LowStockThreshold,
                        v.Inventory.TrackInventory,
                        v.Inventory.RowVersion)))
            .SingleOrDefaultAsync(cancellationToken);
        return variant is null
            ? new Error(AdminErrorCodes.VariantNotFound, "Variant not found.", ErrorType.NotFound)
            : variant;
    }

    private static void ApplyVariants(Product product, IReadOnlyList<UpsertAdminVariantRequest> variants, DateTimeOffset now, bool isCreate)
    {
        foreach (var req in variants)
        {
            var variant = new ProductVariant
            {
                Product = product,
                Sku = req.Sku.Trim(),
                Name = req.Name.Trim(),
                PackageSize = req.PackageSize,
                NetWeightGrams = req.NetWeightGrams,
                BasePrice = req.BasePrice,
                SellingPrice = req.SellingPrice,
                DiscountPrice = req.DiscountPrice,
                IsDefault = req.IsDefault,
                IsActive = req.IsActive,
                DisplayOrder = req.DisplayOrder,
                CreatedAtUtc = now,
                UpdatedAtUtc = now,
            };
            if (req.Inventory is { } inv)
            {
                variant.Inventory = new Inventory
                {
                    Variant = variant,
                    QuantityOnHand = inv.QuantityOnHand,
                    QuantityReserved = inv.QuantityReserved,
                    LowStockThreshold = inv.LowStockThreshold,
                    TrackInventory = inv.TrackInventory,
                    UpdatedAtUtc = now,
                };
            }

            product.Variants.Add(variant);
        }
    }

    private static void SyncVariants(Product product, IReadOnlyList<UpsertAdminVariantRequest> variants, DateTimeOffset now)
    {
        var incomingIds = variants.Where(v => v.Id is not null).Select(v => v.Id!.Value).ToHashSet();
        foreach (var existing in product.Variants.Where(v => !incomingIds.Contains(v.Id)).ToList())
        {
            existing.IsActive = false;
            existing.UpdatedAtUtc = now;
        }

        foreach (var req in variants)
        {
            var variant = req.Id is { } id ? product.Variants.SingleOrDefault(v => v.Id == id) : null;
            if (variant is null)
            {
                ApplyVariants(product, [req], now, isCreate: false);
                continue;
            }

            variant.Sku = req.Sku.Trim();
            variant.Name = req.Name.Trim();
            variant.PackageSize = req.PackageSize;
            variant.NetWeightGrams = req.NetWeightGrams;
            variant.BasePrice = req.BasePrice;
            variant.SellingPrice = req.SellingPrice;
            variant.DiscountPrice = req.DiscountPrice;
            variant.IsDefault = req.IsDefault;
            variant.IsActive = req.IsActive;
            variant.DisplayOrder = req.DisplayOrder;
            variant.UpdatedAtUtc = now;
            if (req.Inventory is { } inv)
            {
                variant.Inventory ??= new Inventory
                {
                    VariantId = variant.Id,
                    UpdatedAtUtc = now,
                };
                if (variant.Inventory.VariantId == Guid.Empty)
                {
                    variant.Inventory.VariantId = variant.Id;
                }

                variant.Inventory.QuantityOnHand = inv.QuantityOnHand;
                variant.Inventory.LowStockThreshold = inv.LowStockThreshold;
                variant.Inventory.TrackInventory = inv.TrackInventory;
                variant.Inventory.UpdatedAtUtc = now;
            }
        }
    }

    private void ApplyImages(Product product, IReadOnlyList<UpsertAdminProductImageRequest> images, DateTimeOffset now)
    {
        foreach (var img in images)
        {
            product.Images.Add(new ProductImage
            {
                Product = product,
                Url = CanonicalCatalogMediaUrl(img.Url),
                AltText = img.AltText.Trim(),
                Width = img.Width,
                Height = img.Height,
                DisplayOrder = img.DisplayOrder,
                IsPrimary = img.IsPrimary,
                VariantId = img.VariantId,
                CreatedAtUtc = now,
            });
        }
    }

    private void SyncImages(Product product, IReadOnlyList<UpsertAdminProductImageRequest> images, DateTimeOffset now)
    {
        product.Images.Clear();
        ApplyImages(product, images, now);
    }

    private async Task ApplyAttributesAsync(Product product, IReadOnlyList<AdminProductAttributeValueDto> attributes, CancellationToken cancellationToken)
    {
        if (attributes.Count == 0)
        {
            return;
        }

        var defs = await db.AttributeDefinitions.Where(a => attributes.Select(x => x.AttributeDefinitionId).Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, cancellationToken);
        foreach (var attr in attributes)
        {
            if (!defs.ContainsKey(attr.AttributeDefinitionId))
            {
                continue;
            }

            product.Attributes.Add(new ProductAttribute
            {
                Product = product,
                AttributeDefinitionId = attr.AttributeDefinitionId,
                Value = attr.Value,
            });
        }
    }
}