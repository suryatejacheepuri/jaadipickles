using FoodCommerce.Application.Catalog;

namespace FoodCommerce.Infrastructure.Catalog;

/// <summary>Used when SignalR is not wired (e.g. unit tests). The API replaces this at startup.</summary>
internal sealed class NullCatalogRealtimeNotifier : ICommerceRealtimeNotifier
{
    public Task PublishPriceChangedAsync(PriceChangedRealtimeEvent evt, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task PublishInventoryChangedAsync(InventoryChangedRealtimeEvent evt, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task PublishProductAvailabilityAsync(ProductAvailabilityRealtimeEvent evt, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task PublishCategoryVisibilityAsync(CategoryVisibilityRealtimeEvent evt, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task PublishBannerChangedAsync(BannerChangedRealtimeEvent evt, CancellationToken cancellationToken) => Task.CompletedTask;
}