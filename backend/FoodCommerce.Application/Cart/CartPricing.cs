using FoodCommerce.Application.Commerce;
using FoodCommerce.Domain.Catalog;
using FoodCommerce.Domain.Commerce;

namespace FoodCommerce.Application.ShoppingCart;

public sealed record PricedCartLine(
    CartLineDto Line,
    decimal TaxableSubtotal,
    decimal CatalogDiscount);

public sealed record CartPricingResult(CartTotalsDto Totals, IReadOnlyList<CartIssueDto> CouponIssues);

/// <summary>Server-side cart totals. Browser-submitted prices are never used.</summary>
public static class CartPricing
{
    public static CartPricingResult Calculate(
        IReadOnlyList<PricedCartLine> lines,
        CommerceCartOptions options,
        Coupon? coupon,
        string currency)
    {
        var subtotal = lines.Sum(l => l.Line.LineSubtotal);
        var catalogDiscount = lines.Sum(l => l.CatalogDiscount);
        var taxableSubtotal = lines.Sum(l => l.TaxableSubtotal);

        var couponIssues = new List<CartIssueDto>();
        decimal couponDiscount = 0;
        var freeDelivery = false;
        string? couponCode = null;

        if (coupon is not null)
        {
            couponCode = coupon.Code;
            if (!CouponRules.IsApplicable(coupon, subtotal, couponIssues))
            {
                coupon = null;
                couponCode = null;
            }
            else
            {
                (couponDiscount, freeDelivery) = CouponRules.ComputeDiscount(coupon, subtotal);
            }
        }

        var discountTotal = catalogDiscount + couponDiscount;
        var afterDiscount = Math.Max(0, subtotal - couponDiscount);

        var taxTotal = Round(lines.Sum(l => l.Line.LineTax));
        var delivery = freeDelivery || afterDiscount >= options.FreeDeliveryThreshold
            ? 0
            : options.DeliveryFlatRate;

        var grand = Round(afterDiscount + taxTotal + delivery);

        return new CartPricingResult(
            new CartTotalsDto(
                Round(subtotal),
                Round(discountTotal),
                taxTotal,
                delivery,
                grand,
                currency,
                couponCode,
                freeDelivery || delivery == 0),
            couponIssues);
    }

    public static PricedCartLine PriceLine(
        CartLineInput input,
        TaxClass? taxClass,
        CommerceCartOptions options)
    {
        var unit = input.EffectivePrice;
        var compare = input.CompareAtPrice;
        var lineSubtotal = Round(unit * input.Quantity);
        var catalogDiscount = compare is { } c && c > unit ? Round((c - unit) * input.Quantity) : 0m;

        var rate = taxClass?.RatePercent ?? 0m;
        var inclusive = taxClass?.PricesIncludeTax ?? true;
        var lineTax = inclusive
            ? Round(lineSubtotal * rate / (100m + rate))
            : Round(lineSubtotal * rate / 100m);

        var lineTotal = inclusive ? lineSubtotal : Round(lineSubtotal + lineTax);

        var priceChanged = input.LastSeenPriceVersion != input.PriceVersion
            || input.LastSeenUnitPrice != unit;

        var line = new CartLineDto(
            input.ItemId,
            input.VariantId,
            input.ProductId,
            input.ProductSlug,
            input.ProductName,
            input.VariantName,
            input.Sku,
            input.ImageUrl,
            input.Quantity,
            input.MaxQuantity,
            unit,
            compare,
            input.PriceVersion,
            input.LastSeenUnitPrice,
            input.LastSeenPriceVersion,
            priceChanged,
            input.Available,
            input.InStock,
            lineSubtotal,
            catalogDiscount,
            lineTax,
            lineTotal);

        return new PricedCartLine(line, lineSubtotal, catalogDiscount);
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}

public sealed record CartLineInput(
    Guid ItemId,
    Guid VariantId,
    Guid ProductId,
    string ProductSlug,
    string ProductName,
    string VariantName,
    string Sku,
    string? ImageUrl,
    int Quantity,
    int MaxQuantity,
    decimal EffectivePrice,
    decimal? CompareAtPrice,
    int PriceVersion,
    decimal LastSeenUnitPrice,
    int LastSeenPriceVersion,
    bool Available,
    bool InStock);

internal static class CouponRules
{
    public static bool IsApplicable(Coupon coupon, decimal subtotal, List<CartIssueDto> issues)
    {
        if (!coupon.IsActive)
        {
            issues.Add(new CartIssueDto(CartErrorCodes.CouponInvalid, "This coupon is no longer active.", null, null));
            return false;
        }

        var now = DateTimeOffset.UtcNow;
        if (coupon.StartsAtUtc is { } start && start > now)
        {
            issues.Add(new CartIssueDto(CartErrorCodes.CouponInvalid, "This coupon is not active yet.", null, null));
            return false;
        }

        if (coupon.EndsAtUtc is { } end && end < now)
        {
            issues.Add(new CartIssueDto(CartErrorCodes.CouponInvalid, "This coupon has expired.", null, null));
            return false;
        }

        if (coupon.MinOrderAmount is { } min && subtotal < min)
        {
            issues.Add(new CartIssueDto(CartErrorCodes.CouponInvalid, $"Add ₹{min:0} or more to use this coupon.", null, null));
            return false;
        }

        if (coupon.UsageLimit is { } limit && coupon.UsageCount >= limit)
        {
            issues.Add(new CartIssueDto(CartErrorCodes.CouponInvalid, "This coupon has reached its usage limit.", null, null));
            return false;
        }

        return true;
    }

    public static (decimal Discount, bool FreeShipping) ComputeDiscount(Coupon coupon, decimal subtotal) =>
        coupon.DiscountType switch
        {
            CouponDiscountType.Percentage => (
                Math.Min(
                    Math.Round(subtotal * coupon.DiscountValue / 100m, 2, MidpointRounding.AwayFromZero),
                    coupon.MaxDiscountAmount ?? decimal.MaxValue),
                false),
            CouponDiscountType.FixedAmount => (Math.Min(coupon.DiscountValue, subtotal), false),
            CouponDiscountType.FreeShipping => (0, true),
            _ => (0, false),
        };
}