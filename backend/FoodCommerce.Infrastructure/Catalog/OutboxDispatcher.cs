using System.Text.Json;
using FoodCommerce.Application.Catalog;
using FoodCommerce.Application.Common;
using FoodCommerce.Domain.Platform;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FoodCommerce.Infrastructure.Catalog;

internal sealed partial class OutboxDispatcher(
    IApplicationDbContext db,
    ICatalogRealtimeNotifier notifier,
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
                if (message.Type == OutboxEventTypes.PriceChanged)
                {
                    var evt = JsonSerializer.Deserialize<PriceChangedRealtimeEvent>(message.PayloadJson)
                        ?? throw new InvalidOperationException("Invalid outbox payload.");
                    await notifier.PublishPriceChangedAsync(evt, cancellationToken);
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