namespace FoodCommerce.Application.Catalog;

public sealed record PriceChangedRealtimeEvent(
    Guid VariantId,
    Guid ProductId,
    string ProductSlug,
    int PriceVersion,
    decimal EffectivePrice,
    string Currency);

/// <summary>
/// Pushes catalogue events to connected clients after the database transaction commits.
/// Phase 4 wires cart reconciliation; Phase 3 implements the hub boundary only.
/// </summary>
public interface ICatalogRealtimeNotifier
{
    Task PublishPriceChangedAsync(PriceChangedRealtimeEvent evt, CancellationToken cancellationToken);
}