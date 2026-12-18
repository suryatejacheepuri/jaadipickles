using FoodCommerce.Application.Catalog;

namespace FoodCommerce.Infrastructure.Catalog;

/// <summary>Used when SignalR is not wired (e.g. unit tests). The API replaces this at startup.</summary>
internal sealed class NullCatalogRealtimeNotifier : ICatalogRealtimeNotifier
{
    public Task PublishPriceChangedAsync(PriceChangedRealtimeEvent evt, CancellationToken cancellationToken) => Task.CompletedTask;
}