using FoodCommerce.Application.ShoppingCart;
using FoodCommerce.Application.Commerce;
using FoodCommerce.Domain.Catalog;
using FoodCommerce.Domain.Commerce;
using Xunit;

namespace FoodCommerce.UnitTests.Application;

public sealed class CartPricingTests
{
  private static readonly CommerceCartOptions Options = new()
  {
    DeliveryFlatRate = 49m,
    FreeDeliveryThreshold = 500m,
  };

  [Fact]
  public void Calculate_applies_flat_delivery_below_threshold()
  {
    var lines = new[]
    {
      PricedLine(200m, taxRate: 5m, inclusive: true, qty: 1),
    };

    var result = CartPricing.Calculate(lines, Options, coupon: null, "INR");

    Assert.Equal(49m, result.Totals.DeliveryTotal);
    Assert.True(result.Totals.GrandTotal > result.Totals.Subtotal);
  }

  [Fact]
  public void Calculate_waives_delivery_above_threshold()
  {
    var lines = new[]
    {
      PricedLine(600m, taxRate: 5m, inclusive: true, qty: 1),
    };

    var result = CartPricing.Calculate(lines, Options, coupon: null, "INR");

    Assert.Equal(0m, result.Totals.DeliveryTotal);
    Assert.True(result.Totals.FreeDelivery);
  }

  [Fact]
  public void Coupon_percentage_is_capped_by_max_discount()
  {
    var coupon = new Coupon
    {
      Code = "SPICE10",
      DiscountType = CouponDiscountType.Percentage,
      DiscountValue = 20m,
      MaxDiscountAmount = 50m,
      IsActive = true,
    };

    var lines = new[] { PricedLine(1000m, 5m, true, 1) };
    var result = CartPricing.Calculate(lines, Options, coupon, "INR");

    Assert.Equal(50m, result.Totals.DiscountTotal);
  }

  private static PricedCartLine PricedLine(decimal unitPrice, decimal taxRate, bool inclusive, int qty)
  {
    var input = new CartLineInput(
      Guid.NewGuid(),
      Guid.NewGuid(),
      Guid.NewGuid(),
      "demo",
      "Demo",
      "500 g",
      "SKU",
      null,
      qty,
      100,
      unitPrice,
      null,
      1,
      unitPrice,
      1,
      true,
      true);

    var tax = new FoodCommerce.Domain.Catalog.TaxClass
    {
      Code = "GST5",
      Name = "GST 5%",
      RatePercent = taxRate,
      PricesIncludeTax = inclusive,
    };

    return CartPricing.PriceLine(input, tax, Options);
  }
}