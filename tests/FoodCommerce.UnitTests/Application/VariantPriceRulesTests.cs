using FoodCommerce.Application.Admin;
using FoodCommerce.Application.Catalog;
using Xunit;

namespace FoodCommerce.UnitTests.Application;

public sealed class VariantPriceRulesTests
{
    public static TheoryData<decimal, decimal, decimal?> ValidPriceCases { get; } = new()
    {
        { 100m, 80m, 70m },
        { 100m, 100m, null },
        { 0m, 0m, 0m },
    };

    [Theory]
    [MemberData(nameof(ValidPriceCases))]
    public void Valid_prices_pass(decimal basePrice, decimal selling, decimal? discount)
    {
        Assert.Null(VariantPriceRules.Validate(basePrice, selling, discount));
    }

    [Fact]
    public void Selling_above_base_fails()
    {
        var err = VariantPriceRules.Validate(80, 100, null);
        Assert.NotNull(err);
        Assert.Equal(AdminErrorCodes.InvalidPrices, err!.Code);
    }

    [Fact]
    public void Discount_above_selling_fails()
    {
        var err = VariantPriceRules.Validate(200, 150, 160);
        Assert.NotNull(err);
    }

    [Fact]
    public void Negative_price_fails()
    {
        Assert.NotNull(VariantPriceRules.Validate(-1, 0, null));
    }
}