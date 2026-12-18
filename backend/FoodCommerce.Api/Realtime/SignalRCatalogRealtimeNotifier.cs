using FoodCommerce.Application.Catalog;
using Microsoft.AspNetCore.SignalR;

namespace FoodCommerce.Api.Realtime;

internal sealed class SignalRCommerceRealtimeNotifier(IHubContext<CommerceHub> hub) : ICommerceRealtimeNotifier
{
    public Task PublishPriceChangedAsync(PriceChangedRealtimeEvent evt, CancellationToken cancellationToken) =>
        hub.Clients.All.SendAsync("priceChanged", evt, cancellationToken);

    public Task PublishInventoryChangedAsync(InventoryChangedRealtimeEvent evt, CancellationToken cancellationToken) =>
        hub.Clients.All.SendAsync("inventoryChanged", evt, cancellationToken);

    public Task PublishProductAvailabilityAsync(ProductAvailabilityRealtimeEvent evt, CancellationToken cancellationToken) =>
        hub.Clients.All.SendAsync("availabilityChanged", evt, cancellationToken);

    public Task PublishCategoryVisibilityAsync(CategoryVisibilityRealtimeEvent evt, CancellationToken cancellationToken) =>
        hub.Clients.All.SendAsync("categoryVisibilityChanged", evt, cancellationToken);

    public Task PublishBannerChangedAsync(BannerChangedRealtimeEvent evt, CancellationToken cancellationToken) =>
        hub.Clients.All.SendAsync("bannerChanged", evt, cancellationToken);
}