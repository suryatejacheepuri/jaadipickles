namespace FoodCommerce.Application.Commerce;

public sealed class CommerceCartOptions
{
    public const string SectionName = "Commerce:Cart";

    public int GuestLifetimeDays { get; set; } = 30;

    public decimal DeliveryFlatRate { get; set; } = 49m;

    public decimal FreeDeliveryThreshold { get; set; } = 999m;
}