namespace FoodCommerce.Application.Staff;

public enum OfflinePaymentMode
{
    Cash = 1,
    Upi = 2,
    Mixed = 3,
}

public sealed record StaffCatalogVariantDto(
    Guid VariantId,
    string Name,
    string Sku,
    int? NetWeightGrams,
    decimal UnitPrice,
    decimal TaxRatePercent,
    bool TrackInventory,
    int QuantityOnHand,
    bool InStock);

public sealed record StaffCatalogProductDto(
    Guid ProductId,
    string Name,
    string Slug,
    string CategoryName,
    string? ImageUrl,
    IReadOnlyList<StaffCatalogVariantDto> Variants);

public sealed record StaffSaleLineRequest(Guid VariantId, int Quantity);

public sealed record RecordStaffSaleRequest(
    string IdempotencyKey,
    string CustomerName,
    string CustomerMobile,
    IReadOnlyList<StaffSaleLineRequest> Lines,
    OfflinePaymentMode PaymentMode,
    decimal? CashAmount,
    decimal? UpiAmount,
    string? Note);

public sealed record StaffSaleResultDto(
    Guid OrderId,
    string OrderNumber,
    decimal GrandTotal,
    decimal CashAmount,
    decimal UpiAmount,
    DateTimeOffset PlacedAtUtc);

public sealed record StaffCustomerLookupDto(string FullName, string MobileNumber, string Source);

public static class StaffErrorCodes
{
    public const string CustomerNotFound = "staff.customer_not_found";
    public const string InvalidSale = "staff.invalid_sale";
    public const string InsufficientInventory = "staff.insufficient_inventory";
    public const string VariantNotFound = "staff.variant_not_found";
}