using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace FoodCommerce.Api.Realtime;

/// <summary>
/// Storefront real-time channel. Phase 3 publishes price events after SQL commit; cart reconciliation arrives in Phase 4.
/// </summary>
[AllowAnonymous]
public sealed class CommerceHub : Hub
{
    public const string HubPath = "/hubs/commerce";
}