namespace FoodCommerce.Application.ShoppingCart;

public static class CartErrorCodes
{
    public const string ItemNotFound = "cart.item_not_found";
    public const string VariantNotFound = "cart.variant_not_found";
    public const string VariantUnavailable = "cart.variant_unavailable";
    public const string ProductUnavailable = "cart.product_unavailable";
    public const string InsufficientInventory = "cart.insufficient_inventory";
    public const string InvalidQuantity = "cart.invalid_quantity";
    public const string ConcurrencyConflict = "cart.concurrency_conflict";
    public const string CouponInvalid = "cart.coupon_invalid";
}

public sealed record CartIssueDto(string Code, string Message, Guid? ItemId, Guid? VariantId);

public sealed record CartLineDto(
    Guid Id,
    Guid VariantId,
    Guid ProductId,
    string ProductSlug,
    string ProductName,
    string VariantName,
    string Sku,
    string? ImageUrl,
    int Quantity,
    int MaxQuantity,
    decimal UnitPrice,
    decimal? CompareAtPrice,
    int PriceVersion,
    decimal LastSeenUnitPrice,
    int LastSeenPriceVersion,
    bool PriceChanged,
    bool Available,
    bool InStock,
    decimal LineSubtotal,
    decimal LineDiscount,
    decimal LineTax,
    decimal LineTotal);

public sealed record CartTotalsDto(
    decimal Subtotal,
    decimal DiscountTotal,
    decimal TaxTotal,
    decimal DeliveryTotal,
    decimal GrandTotal,
    string Currency,
    string? CouponCode,
    bool FreeDelivery);

public sealed record CartDto(
    Guid Id,
    byte[] RowVersion,
    IReadOnlyList<CartLineDto> Lines,
    CartTotalsDto Totals,
    IReadOnlyList<CartIssueDto> Issues,
    int ItemCount,
    Guid? GuestSessionId = null);

public sealed record AddCartItemRequest(Guid VariantId, int Quantity);

public sealed record UpdateCartItemQuantityRequest(int Quantity, byte[] RowVersion);

public sealed record ChangeCartItemVariantRequest(Guid VariantId, int Quantity, byte[] RowVersion);

public sealed record ApplyCartCouponRequest(string Code, byte[] RowVersion);

public sealed record MergeGuestCartRequest(Guid GuestId);