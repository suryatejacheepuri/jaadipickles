namespace FoodCommerce.Infrastructure.Persistence;

/// <summary>SQL Server schemas grouping tables by bounded context.</summary>
internal static class Schemas
{
    public const string Identity = "auth";
    public const string Catalog = "catalog";
    public const string Sales = "sales";
    public const string Payments = "payments";
    public const string Marketing = "marketing";
    public const string Platform = "platform";

    public const string LongText = "nvarchar(max)";
}
