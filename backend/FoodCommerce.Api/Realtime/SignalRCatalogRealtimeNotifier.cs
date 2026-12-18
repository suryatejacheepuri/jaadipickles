using FoodCommerce.Application.Catalog;
using Microsoft.AspNetCore.SignalR;

namespace FoodCommerce.Api.Realtime;

internal sealed class SignalRCatalogRealtimeNotifier(IHubContext<CommerceHub> hub) : ICatalogRealtimeNotifier
{
    public Task PublishPriceChangedAsync(PriceChangedRealtimeEvent evt, CancellationToken cancellationToken) =>
        hub.Clients.All.SendAsync("priceChanged", evt, cancellationToken);
}