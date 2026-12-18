namespace FoodCommerce.Application.Catalog;

public sealed record PriceChangedRealtimeEvent(
    Guid VariantId,
    Guid ProductId,
    string ProductSlug,
    int PriceVersion,
    decimal EffectivePrice,
    string Currency);

public sealed record InventoryChangedRealtimeEvent(
    Guid VariantId,
    Guid ProductId,
    string ProductSlug,
    int QuantityAvailable,
    bool InStock);

public sealed record ProductAvailabilityRealtimeEvent(
    Guid ProductId,
    string ProductSlug,
    bool IsPublished,
    bool InStock);

public sealed record CategoryVisibilityRealtimeEvent(
    Guid CategoryId,
    string CategorySlug,
    bool IsVisible,
    bool IsActive,
    bool ShowInNavigation);

public sealed record BannerChangedRealtimeEvent(
    Guid BannerId,
    string Placement,
    bool IsActive);

/// <summary>
/// Pushes catalogue and commerce events to connected clients after the database transaction commits.
/// </summary>
public interface ICommerceRealtimeNotifier
{
    Task PublishPriceChangedAsync(PriceChangedRealtimeEvent evt, CancellationToken cancellationToken);

    Task PublishInventoryChangedAsync(InventoryChangedRealtimeEvent evt, CancellationToken cancellationToken);

    Task PublishProductAvailabilityAsync(ProductAvailabilityRealtimeEvent evt, CancellationToken cancellationToken);

    Task PublishCategoryVisibilityAsync(CategoryVisibilityRealtimeEvent evt, CancellationToken cancellationToken);

    Task PublishBannerChangedAsync(BannerChangedRealtimeEvent evt, CancellationToken cancellationToken);
}