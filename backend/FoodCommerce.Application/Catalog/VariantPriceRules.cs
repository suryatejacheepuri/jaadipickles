using FoodCommerce.Application.Admin;
using FoodCommerce.Application.Common;

namespace FoodCommerce.Application.Catalog;

public static class VariantPriceRules
{
    public static Error? Validate(decimal basePrice, decimal sellingPrice, decimal? discountPrice)
    {
        if (basePrice < 0 || sellingPrice < 0 || discountPrice is < 0)
        {
            return new Error(AdminErrorCodes.InvalidPrices, "Prices cannot be negative.", ErrorType.Validation);
        }

        if (sellingPrice > basePrice)
        {
            return new Error(AdminErrorCodes.InvalidPrices, "Selling price cannot exceed the base (MRP) price.", ErrorType.Validation);
        }

        if (discountPrice is { } d && d > sellingPrice)
        {
            return new Error(AdminErrorCodes.InvalidPrices, "Discount price cannot exceed the selling price.", ErrorType.Validation);
        }

        return null;
    }
}