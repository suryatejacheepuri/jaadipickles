using FoodCommerce.Application.ShoppingCart;
using FoodCommerce.Application.Checkout;
using FoodCommerce.Application.Commerce;
using FoodCommerce.Application.Common;
using FoodCommerce.Domain.Catalog;
using FoodCommerce.Domain.Commerce;
using CommerceCart = FoodCommerce.Domain.Commerce.Cart;
using Microsoft.EntityFrameworkCore;

namespace FoodCommerce.Infrastructure.Checkout;

/// <summary>Builds a priced cart snapshot for checkout using the same rules as <see cref="Cart.CartService"/>.</summary>
internal static class CheckoutCartEvaluator
{
    public static async Task<Result<EvaluatedCart>> EvaluateAsync(
        IApplicationDbContext db,
        Guid userId,
        byte[]? expectedRowVersion,
        CommerceCartOptions options,
        CancellationToken cancellationToken)
    {
        var cart = await db.Carts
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
            .Include(c => c.Coupon)
            .SingleOrDefaultAsync(c => c.UserId == userId, cancellationToken);

        if (cart is null || cart.Items.Count == 0)
        {
            return new Error(CheckoutErrorCodes.CartEmpty, "Your bag is empty.", ErrorType.Validation);
        }

        if (expectedRowVersion is { Length: > 0 } && !cart.RowVersion.SequenceEqual(expectedRowVersion))
        {
            return new Error(CheckoutErrorCodes.ConcurrencyConflict, "Your bag was updated. Refresh and try again.", ErrorType.Conflict);
        }

        var issues = new List<CartIssueDto>();
        var pricedLines = new List<PricedCartLine>();
        foreach (var item in cart.Items.OrderBy(i => i.AddedAtUtc))
        {
            var variant = item.Variant;
            var product = variant.Product;
            var sellable = SellableState.From(variant);
            var image = product.Images.OrderByDescending(i => i.IsPrimary).ThenBy(i => i.DisplayOrder).Select(i => i.Url).FirstOrDefault();

            if (sellable.Error is not null)
            {
                issues.Add(new CartIssueDto(sellable.Error.Code, sellable.Error.Message, item.Id, variant.Id));
            }

            if (item.LastSeenPriceVersion != variant.PriceVersion || item.LastSeenUnitPrice != variant.EffectivePrice)
            {
                issues.Add(new CartIssueDto(
                    "cart.price_changed",
                    $"The price for {product.Name} ({variant.Name}) changed.",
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

            pricedLines.Add(CartPricing.PriceLine(input, product.TaxClass, options));
        }

        var currency = cart.Items.First().Variant.Currency;
        var pricing = CartPricing.Calculate(pricedLines, options, cart.Coupon, currency);
        issues.AddRange(pricing.CouponIssues);

        var blocking = issues.Where(i => i.Code != CartErrorCodes.CouponInvalid).ToList();
        if (blocking.Count > 0 || pricedLines.Any(l => !l.Line.Available || !l.Line.InStock))
        {
            return new Error(
                CheckoutErrorCodes.CartBlocked,
                "Resolve bag issues before checkout (stock, availability or price changes).",
                ErrorType.Validation);
        }

        if (issues.Any(i => i.Code == "cart.price_changed"))
        {
            return new Error(CheckoutErrorCodes.CartBlocked, "Accept updated prices in your bag before checkout.", ErrorType.Validation);
        }

        return new EvaluatedCart(cart, pricedLines, pricing.Totals);
    }

    private sealed record SellableState(int MaxQuantity, bool InStock, Error? Error)
    {
        public static SellableState From(ProductVariant variant)
        {
            var product = variant.Product;
            if (product.Status != ProductStatus.Published)
            {
                return new SellableState(0, false, new Error(CartErrorCodes.ProductUnavailable, "Product unavailable.", ErrorType.Validation));
            }

            if (!variant.IsActive)
            {
                return new SellableState(0, false, new Error(CartErrorCodes.VariantUnavailable, "Variant unavailable.", ErrorType.Validation));
            }

            var available = variant.Inventory is null || !variant.Inventory.TrackInventory
                ? 100
                : Math.Max(0, variant.Inventory.QuantityOnHand - variant.Inventory.QuantityReserved);
            var max = Math.Min(100, available);
            return new SellableState(max, max > 0, max > 0 ? null : new Error(CartErrorCodes.InsufficientInventory, "Out of stock.", ErrorType.Validation));
        }
    }

    internal sealed record EvaluatedCart(CommerceCart Cart, IReadOnlyList<PricedCartLine> Lines, CartTotalsDto Totals);
}