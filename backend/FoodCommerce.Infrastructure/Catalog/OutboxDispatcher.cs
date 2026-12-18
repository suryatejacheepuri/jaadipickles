using System.Text.Json;
using FoodCommerce.Application.Catalog;
using FoodCommerce.Application.Common;
using FoodCommerce.Domain.Platform;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FoodCommerce.Infrastructure.Catalog;

internal sealed partial class OutboxDispatcher(
    IApplicationDbContext db,
    ICommerceRealtimeNotifier notifier,
    TimeProvider timeProvider,
    ILogger<OutboxDispatcher> logger) : IOutboxDispatcher
{
    public async Task DispatchPendingAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var batch = await db.OutboxMessages
            .Where(m => m.ProcessedAtUtc == null && (m.NextAttemptAtUtc == null || m.NextAttemptAtUtc <= now))
            .OrderBy(m => m.OccurredAtUtc)
            .Take(50)
            .ToListAsync(cancellationToken);

        foreach (var message in batch)
        {
            try
            {
                switch (message.Type)
                {
                    case OutboxEventTypes.PriceChanged:
                    {
                        var evt = JsonSerializer.Deserialize<PriceChangedRealtimeEvent>(message.PayloadJson)
                            ?? throw new InvalidOperationException("Invalid outbox payload.");
                        await notifier.PublishPriceChangedAsync(evt, cancellationToken);
                        break;
                    }
                    case OutboxEventTypes.InventoryChanged:
                    {
                        var evt = JsonSerializer.Deserialize<InventoryChangedRealtimeEvent>(message.PayloadJson)
                            ?? throw new InvalidOperationException("Invalid outbox payload.");
                        await notifier.PublishInventoryChangedAsync(evt, cancellationToken);
                        break;
                    }
                    case OutboxEventTypes.ProductAvailabilityChanged:
                    {
                        var evt = JsonSerializer.Deserialize<ProductAvailabilityRealtimeEvent>(message.PayloadJson)
                            ?? throw new InvalidOperationException("Invalid outbox payload.");
                        await notifier.PublishProductAvailabilityAsync(evt, cancellationToken);
                        break;
                    }
                    case OutboxEventTypes.CategoryVisibilityChanged:
                    {
                        var evt = JsonSerializer.Deserialize<CategoryVisibilityRealtimeEvent>(message.PayloadJson)
                            ?? throw new InvalidOperationException("Invalid outbox payload.");
                        await notifier.PublishCategoryVisibilityAsync(evt, cancellationToken);
                        break;
                    }
                    case OutboxEventTypes.BannerChanged:
                    {
                        var evt = JsonSerializer.Deserialize<BannerChangedRealtimeEvent>(message.PayloadJson)
                            ?? throw new InvalidOperationException("Invalid outbox payload.");
                        await notifier.PublishBannerChangedAsync(evt, cancellationToken);
                        break;
                    }
                    default:
                        throw new InvalidOperationException($"Unknown outbox message type '{message.Type}'.");
                }

                message.ProcessedAtUtc = now;
                message.LastError = null;
            }
            catch (Exception ex)
            {
                message.AttemptCount++;
                message.LastError = ex.Message.Length > 512 ? ex.Message[..512] : ex.Message;
                message.NextAttemptAtUtc = now.AddSeconds(Math.Min(300, 5 * message.AttemptCount));
                LogDispatchFailed(logger, message.Id, ex);
            }
        }

        if (batch.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Outbox message {MessageId} dispatch failed")]
    private static partial void LogDispatchFailed(ILogger logger, Guid messageId, Exception ex);
}