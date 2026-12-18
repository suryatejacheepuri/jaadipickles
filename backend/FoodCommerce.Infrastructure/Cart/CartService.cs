using FluentValidation;
using FoodCommerce.Application.Cart;
using FoodCommerce.Application.Commerce;
using FoodCommerce.Infrastructure.Persistence;
using FoodCommerce.Application.Common;
using FoodCommerce.Domain.Catalog;
using FoodCommerce.Domain.Commerce;
using CommerceCart = FoodCommerce.Domain.Commerce.Cart;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FoodCommerce.Infrastructure.ShoppingCart;

internal sealed class CartService(
    ApplicationDbContext db,
    TimeProvider timeProvider,
    IOptions<CommerceCartOptions> cartOptions,
    IValidator<AddCartItemRequest> addValidator,
    IValidator<UpdateCartItemQuantityRequest> quantityValidator,
    IValidator<ChangeCartItemVariantRequest> variantValidator,
    IValidator<ApplyCartCouponRequest> couponValidator,
    IValidator<MergeGuestCartRequest> mergeValidator) : ICartService
{
    private readonly CommerceCartOptions _options = cartOptions.Value;

    public Task<Result<CartDto>> GetCartAsync(CartOwner owner, CancellationToken cancellationToken) =>
        MapCartAsync(owner, null, cancellationToken);

    public async Task<Result<CartDto>> AddItemAsync(CartOwner owner, AddCartItemRequest request, CancellationToken cancellationToken)
    {
        if (await ValidateAsync(addValidator, request, cancellationToken) is { } err)
        {
            return err;
        }

        var variant = await LoadSellableVariantAsync(request.VariantId, cancellationToken);
        if (variant is null)
        {
            return new Error(CartErrorCodes.VariantNotFound, "This pack size is no longer available.", ErrorType.NotFound);
        }

        if (variant.SellableError is { } sellable)
        {
            return sellable;
        }

        if (request.Quantity > variant.MaxQuantity)
        {
            return new Error(
                CartErrorCodes.InsufficientInventory,
                variant.MaxQuantity == 0 ? "This item is out of stock." : $"Only {variant.MaxQuantity} left in stock.",
                ErrorType.Validation);
        }

        var cart = await GetOrCreateTrackedCartAsync(owner, cancellationToken);
        var now = timeProvider.GetUtcNow();
        var existing = cart.Items.FirstOrDefault(i => i.VariantId == variant.Id);
        if (existing is not null)
        {
            var newQty = existing.Quantity + request.Quantity;
            if (newQty > 100 || newQty > variant.MaxQuantity)
            {
                return new Error(CartErrorCodes.InsufficientInventory, $"Only {variant.MaxQuantity} can be added.", ErrorType.Validation);
            }

            existing.Quantity = newQty;
            existing.UpdatedAtUtc = now;
        }
        else
        {
            cart.Items.Add(new CartItem
            {
                Id = Guid.NewGuid(),
                CartId = cart.Id,
                VariantId = variant.Id,
                Quantity = request.Quantity,
                LastSeenUnitPrice = variant.EffectivePrice,
                LastSeenPriceVersion = variant.PriceVersion,
                AddedAtUtc = now,
                UpdatedAtUtc = now,
            });
        }

        cart.UpdatedAtUtc = now;
        await db.SaveChangesAsync(cancellationToken);
        return await MapCartAsync(owner, cart.Id, cancellationToken);
    }

    public async Task<Result<CartDto>> UpdateItemQuantityAsync(
        CartOwner owner,
        Guid itemId,
        UpdateCartItemQuantityRequest request,
        CancellationToken cancellationToken)
    {
        if (await ValidateAsync(quantityValidator, request, cancellationToken) is { } err)
        {
            return err;
        }

        var cart = await LoadTrackedCartAsync(owner, cancellationToken);
        if (cart is null)
        {
            return new Error(CartErrorCodes.ItemNotFound, "Cart line not found.", ErrorType.NotFound);
        }

        if (request.RowVersion.Length > 0 && !cart.RowVersion.SequenceEqual(request.RowVersion))
        {
            return new Error(CartErrorCodes.ConcurrencyConflict, "Your bag was updated elsewhere. We refreshed it for you.", ErrorType.Conflict);
        }

        var item = cart.Items.SingleOrDefault(i => i.Id == itemId);
        if (item is null)
        {
            return new Error(CartErrorCodes.ItemNotFound, "Cart line not found.", ErrorType.NotFound);
        }

        await db.Entry(item).Reference(i => i.Variant).LoadAsync(cancellationToken);
        await db.Entry(item.Variant).Reference(v => v.Product).LoadAsync(cancellationToken);
        await db.Entry(item.Variant).Reference(v => v.Inventory).LoadAsync(cancellationToken);

        var sellable = SellableState.From(item.Variant);
        if (sellable.Error is { } se)
        {
            return se;
        }

        if (request.Quantity > sellable.MaxQuantity)
        {
            return new Error(CartErrorCodes.InsufficientInventory, $"Only {sellable.MaxQuantity} left in stock.", ErrorType.Validation);
        }

        item.Quantity = request.Quantity;
        item.UpdatedAtUtc = timeProvider.GetUtcNow();
        cart.UpdatedAtUtc = item.UpdatedAtUtc;
        await db.SaveChangesAsync(cancellationToken);
        return await MapCartAsync(owner, cart.Id, cancellationToken);
    }

    public async Task<Result<CartDto>> ChangeItemVariantAsync(
        CartOwner owner,
        Guid itemId,
        ChangeCartItemVariantRequest request,
        CancellationToken cancellationToken)
    {
        if (await ValidateAsync(variantValidator, request, cancellationToken) is { } err)
        {
            return err;
        }

        var cart = await LoadTrackedCartAsync(owner, cancellationToken);
        if (cart is null)
        {
            return new Error(CartErrorCodes.ItemNotFound, "Cart line not found.", ErrorType.NotFound);
        }

        if (request.RowVersion.Length > 0 && !cart.RowVersion.SequenceEqual(request.RowVersion))
        {
            return new Error(CartErrorCodes.ConcurrencyConflict, "Your bag was updated elsewhere. We refreshed it for you.", ErrorType.Conflict);
        }

        var item = cart.Items.SingleOrDefault(i => i.Id == itemId);
        if (item is null)
        {
            return new Error(CartErrorCodes.ItemNotFound, "Cart line not found.", ErrorType.NotFound);
        }

        var variant = await LoadSellableVariantAsync(request.VariantId, cancellationToken);
        if (variant is null)
        {
            return new Error(CartErrorCodes.VariantNotFound, "This pack size is no longer available.", ErrorType.NotFound);
        }

        if (variant.SellableError is { } sellable)
        {
            return sellable;
        }

        if (request.Quantity > variant.MaxQuantity)
        {
            return new Error(CartErrorCodes.InsufficientInventory, $"Only {variant.MaxQuantity} left in stock.", ErrorType.Validation);
        }

        var duplicate = cart.Items.FirstOrDefault(i => i.Id != itemId && i.VariantId == request.VariantId);
        var now = timeProvider.GetUtcNow();
        if (duplicate is not null)
        {
            var mergedQty = duplicate.Quantity + request.Quantity;
            if (mergedQty > 100 || mergedQty > variant.MaxQuantity)
            {
                return new Error(CartErrorCodes.InsufficientInventory, $"Only {variant.MaxQuantity} can be added.", ErrorType.Validation);
            }

            duplicate.Quantity = mergedQty;
            duplicate.LastSeenUnitPrice = variant.EffectivePrice;
            duplicate.LastSeenPriceVersion = variant.PriceVersion;
            duplicate.UpdatedAtUtc = now;
            cart.Items.Remove(item);
        }
        else
        {
            item.VariantId = request.VariantId;
            item.Quantity = request.Quantity;
            item.LastSeenUnitPrice = variant.EffectivePrice;
            item.LastSeenPriceVersion = variant.PriceVersion;
            item.UpdatedAtUtc = now;
        }

        cart.UpdatedAtUtc = now;
        await db.SaveChangesAsync(cancellationToken);
        return await MapCartAsync(owner, cart.Id, cancellationToken);
    }

    public async Task<Result<CartDto>> RemoveItemAsync(CartOwner owner, Guid itemId, byte[] rowVersion, CancellationToken cancellationToken)
    {
        var cart = await LoadTrackedCartAsync(owner, cancellationToken);
        if (cart is null)
        {
            return new Error(CartErrorCodes.ItemNotFound, "Cart line not found.", ErrorType.NotFound);
        }

        if (rowVersion.Length > 0 && !cart.RowVersion.SequenceEqual(rowVersion))
        {
            return new Error(CartErrorCodes.ConcurrencyConflict, "Your bag was updated elsewhere. We refreshed it for you.", ErrorType.Conflict);
        }

        var item = cart.Items.SingleOrDefault(i => i.Id == itemId);
        if (item is null)
        {
            return new Error(CartErrorCodes.ItemNotFound, "Cart line not found.", ErrorType.NotFound);
        }

        cart.Items.Remove(item);
        cart.UpdatedAtUtc = timeProvider.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return await MapCartAsync(owner, cart.Id, cancellationToken);
    }

    public async Task<Result<CartDto>> ApplyCouponAsync(CartOwner owner, ApplyCartCouponRequest request, CancellationToken cancellationToken)
    {
        if (await ValidateAsync(couponValidator, request, cancellationToken) is { } err)
        {
            return err;
        }

        var cart = await LoadTrackedCartAsync(owner, cancellationToken);
        if (cart is null)
        {
            return await GetCartAsync(owner, cancellationToken);
        }

        if (request.RowVersion.Length > 0 && !cart.RowVersion.SequenceEqual(request.RowVersion))
        {
            return new Error(CartErrorCodes.ConcurrencyConflict, "Your bag was updated elsewhere. We refreshed it for you.", ErrorType.Conflict);
        }

        var code = request.Code.Trim().ToUpperInvariant();
        var coupon = await db.Coupons.SingleOrDefaultAsync(c => c.Code == code, cancellationToken);
        if (coupon is null)
        {
            return new Error(CartErrorCodes.CouponInvalid, "We could not find that coupon code.", ErrorType.Validation);
        }

        cart.CouponId = coupon.Id;
        cart.UpdatedAtUtc = timeProvider.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return await MapCartAsync(owner, cart.Id, cancellationToken);
    }

    public async Task<Result<CartDto>> RemoveCouponAsync(CartOwner owner, byte[] rowVersion, CancellationToken cancellationToken)
    {
        var cart = await LoadTrackedCartAsync(owner, cancellationToken);
        if (cart is null)
        {
            return await GetCartAsync(owner, cancellationToken);
        }

        if (rowVersion.Length > 0 && !cart.RowVersion.SequenceEqual(rowVersion))
        {
            return new Error(CartErrorCodes.ConcurrencyConflict, "Your bag was updated elsewhere. We refreshed it for you.", ErrorType.Conflict);
        }

        cart.CouponId = null;
        cart.UpdatedAtUtc = timeProvider.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return await MapCartAsync(owner, cart.Id, cancellationToken);
    }

    public async Task<Result<CartDto>> AcknowledgePricesAsync(CartOwner owner, byte[] rowVersion, CancellationToken cancellationToken)
    {
        var cart = await LoadTrackedCartAsync(owner, cancellationToken);
        if (cart is null)
        {
            return await GetCartAsync(owner, cancellationToken);
        }

        if (rowVersion.Length > 0 && !cart.RowVersion.SequenceEqual(rowVersion))
        {
            return new Error(CartErrorCodes.ConcurrencyConflict, "Your bag was updated elsewhere. We refreshed it for you.", ErrorType.Conflict);
        }

        var now = timeProvider.GetUtcNow();
        foreach (var item in cart.Items)
        {
            await db.Entry(item).Reference(i => i.Variant).LoadAsync(cancellationToken);
            item.LastSeenUnitPrice = item.Variant.EffectivePrice;
            item.LastSeenPriceVersion = item.Variant.PriceVersion;
            item.UpdatedAtUtc = now;
        }

        cart.UpdatedAtUtc = now;
        await db.SaveChangesAsync(cancellationToken);
        return await MapCartAsync(owner, cart.Id, cancellationToken);
    }

    public async Task<Result<CartDto>> MergeGuestCartAsync(Guid userId, Guid guestId, CancellationToken cancellationToken)
    {
        var request = new MergeGuestCartRequest(guestId);
        if (await ValidateAsync(mergeValidator, request, cancellationToken) is { } err)
        {
            return err;
        }

        var guestCart = await db.Carts
            .Include(c => c.Items)
            .SingleOrDefaultAsync(c => c.GuestId == guestId, cancellationToken);
        if (guestCart is null || guestCart.Items.Count == 0)
        {
            return await GetCartAsync(new CartOwner(userId, null), cancellationToken);
        }

        var userCart = await GetOrCreateTrackedCartAsync(new CartOwner(userId, null), cancellationToken);
        var now = timeProvider.GetUtcNow();
        foreach (var guestItem in guestCart.Items)
        {
            var variant = await LoadSellableVariantAsync(guestItem.VariantId, cancellationToken);
            if (variant is null || variant.SellableError is not null)
            {
                continue;
            }

            var existing = userCart.Items.FirstOrDefault(i => i.VariantId == guestItem.VariantId);
            var qty = Math.Min(guestItem.Quantity, variant.MaxQuantity);
            if (qty <= 0)
            {
                continue;
            }

            if (existing is not null)
            {
                existing.Quantity = Math.Min(100, existing.Quantity + qty);
                existing.UpdatedAtUtc = now;
            }
            else
            {
                userCart.Items.Add(new CartItem
                {
                    Id = Guid.NewGuid(),
                    CartId = userCart.Id,
                    VariantId = guestItem.VariantId,
                    Quantity = qty,
                    LastSeenUnitPrice = variant.EffectivePrice,
                    LastSeenPriceVersion = variant.PriceVersion,
                    AddedAtUtc = now,
                    UpdatedAtUtc = now,
                });
            }
        }

        db.Carts.Remove(guestCart);
        userCart.UpdatedAtUtc = now;
        await db.SaveChangesAsync(cancellationToken);
        return await MapCartAsync(new CartOwner(userId, null), userCart.Id, cancellationToken);
    }

    private async Task<Result<CartDto>> MapCartAsync(CartOwner owner, Guid? cartId, CancellationToken cancellationToken)
    {
        var query = db.Carts.AsNoTracking()
            .Include(c => c.Coupon)
            .Include(c => c.Items)
            .ThenInclude(i => i.Variant)
            .ThenInclude(v => v.Product)
            .ThenInclude(p => p.TaxClass)
            .Include(c => c.Items)
            .ThenInclude(i => i.Variant)
            .ThenInclude(v => v.Inventory)
            .Include(c => c.Items)
            .ThenInclude(i => i.Variant)
            .ThenInclude(v => v.Product)
            .ThenInclude(p => p.Images)
            .AsQueryable();

        var cart = owner.UserId is { } uid
            ? await query.SingleOrDefaultAsync(c => c.UserId == uid, cancellationToken)
            : await query.SingleOrDefaultAsync(c => c.GuestId == owner.GuestId, cancellationToken);

        if (cart is null)
        {
            return new CartDto(
                Guid.Empty,
                [],
                [],
                new CartTotalsDto(0, 0, 0, 0, 0, "INR", null, false),
                [],
                0);
        }

        var issues = new List<CartIssueDto>();
        var pricedLines = new List<PricedCartLine>();
        foreach (var item in cart.Items.OrderBy(i => i.AddedAtUtc))
        {
            var variant = item.Variant;
            var product = variant.Product;
            var sellable = SellableState.From(variant);
            var image = product.Images
                .OrderByDescending(i => i.IsPrimary)
                .ThenBy(i => i.DisplayOrder)
                .Select(i => i.Url)
                .FirstOrDefault();

            if (sellable.Error is not null)
            {
                issues.Add(new CartIssueDto(
                    sellable.Error.Code,
                    sellable.Error.Message,
                    item.Id,
                    variant.Id));
            }

            if (item.LastSeenPriceVersion != variant.PriceVersion || item.LastSeenUnitPrice != variant.EffectivePrice)
            {
                issues.Add(new CartIssueDto(
                    "cart.price_changed",
                    $"The price for {product.Name} ({variant.Name}) changed to ₹{variant.EffectivePrice:0.##}.",
                    item.Id,
                    variant.Id));
            }

            var compare = variant.DiscountPrice is { } d && d < variant.SellingPrice ? variant.SellingPrice : (decimal?)null;
            var input = new CartLineInput(
                item.Id,
                variant.Id,
                product.Id,
                product.Slug,
                product.Name,
                variant.Name,
                variant.Sku,
                image,
                item.Quantity,
                sellable.MaxQuantity,
                variant.EffectivePrice,
                compare,
                variant.PriceVersion,
                item.LastSeenUnitPrice,
                item.LastSeenPriceVersion,
                sellable.Error is null,
                sellable.InStock);

            pricedLines.Add(CartPricing.PriceLine(input, product.TaxClass, _options));
        }

        var currency = cart.Items.FirstOrDefault()?.Variant.Currency ?? "INR";

        var pricing = CartPricing.Calculate(pricedLines, _options, cart.Coupon, currency);
        issues.AddRange(pricing.CouponIssues);

        return new CartDto(
            cart.Id,
            cart.RowVersion,
            pricedLines.Select(p => p.Line).ToList(),
            pricing.Totals,
            issues,
            cart.Items.Sum(i => i.Quantity));
    }

    private async Task<CommerceCart> GetOrCreateTrackedCartAsync(CartOwner owner, CancellationToken cancellationToken)
    {
        var existing = await LoadTrackedCartAsync(owner, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var now = timeProvider.GetUtcNow();
        var expires = now.AddDays(_options.GuestLifetimeDays);
        var cart = new CommerceCart
        {
            Id = Guid.NewGuid(),
            UserId = owner.UserId,
            GuestId = owner.UserId is null ? owner.GuestId : null,
            ExpiresAtUtc = owner.UserId is null ? expires : null,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };
        db.Carts.Add(cart);
        await db.SaveChangesAsync(cancellationToken);
        return cart;
    }

    private Task<CommerceCart?> LoadTrackedCartAsync(CartOwner owner, CancellationToken cancellationToken) =>
        owner.UserId is { } uid
            ? db.Carts.Include(c => c.Items).SingleOrDefaultAsync(c => c.UserId == uid, cancellationToken)
            : db.Carts.Include(c => c.Items).SingleOrDefaultAsync(c => c.GuestId == owner.GuestId, cancellationToken);

    private async Task<SellableVariant?> LoadSellableVariantAsync(Guid variantId, CancellationToken cancellationToken)
    {
        var variant = await db.ProductVariants
            .Include(v => v.Product)
            .Include(v => v.Inventory)
            .AsNoTracking()
            .SingleOrDefaultAsync(v => v.Id == variantId, cancellationToken);
        if (variant is null)
        {
            return null;
        }

        var state = SellableState.From(variant);
        return new SellableVariant(variant.Id, variant.EffectivePrice, variant.PriceVersion, state.MaxQuantity, state.InStock, state.Error);
    }

    private static async Task<Error?> ValidateAsync<T>(IValidator<T> validator, T instance, CancellationToken cancellationToken)
    {
        var result = await validator.ValidateAsync(instance, cancellationToken);
        if (result.IsValid)
        {
            return null;
        }

        var errors = result.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
        return Error.Validation(errors);
    }

    private sealed record SellableVariant(
        Guid Id,
        decimal EffectivePrice,
        int PriceVersion,
        int MaxQuantity,
        bool InStock,
        Error? SellableError);

    private sealed record SellableState(int MaxQuantity, bool InStock, Error? Error)
    {
        public static SellableState From(ProductVariant variant)
        {
            var product = variant.Product;
            if (product.Status != ProductStatus.Published)
            {
                return new SellableState(0, false, new Error(CartErrorCodes.ProductUnavailable, "This product is no longer available.", ErrorType.Validation));
            }

            if (!variant.IsActive)
            {
                return new SellableState(0, false, new Error(CartErrorCodes.VariantUnavailable, "This pack size is no longer available.", ErrorType.Validation));
            }

            var available = variant.Inventory is null || !variant.Inventory.TrackInventory
                ? 100
                : Math.Max(0, variant.Inventory.QuantityOnHand - variant.Inventory.QuantityReserved);
            var max = Math.Min(100, available);
            var inStock = max > 0;
            return new SellableState(max, inStock, inStock ? null : new Error(CartErrorCodes.InsufficientInventory, "This item is out of stock.", ErrorType.Validation));
        }
    }
}