using FoodCommerce.Domain.Platform;
using FoodCommerce.Application.Common;
using FoodCommerce.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FoodCommerce.Infrastructure.Security;

public interface IRateLimitCounterStore
{
    /// <summary>
    /// Attempts to consume <paramref name="permitCount"/> permits. Returns remaining permits in the window,
    /// or a negative value when the limit is exceeded.
    /// </summary>
    Task<int> TryAcquireAsync(string partitionKey, int permitCount, int permitLimit, TimeSpan window, CancellationToken cancellationToken);
}

internal sealed class SqlRateLimitCounterStore(
    IApplicationDbContext db,
    TimeProvider timeProvider,
    ILogger<SqlRateLimitCounterStore> logger) : IRateLimitCounterStore
{
    public async Task<int> TryAcquireAsync(
        string partitionKey,
        int permitCount,
        int permitLimit,
        TimeSpan window,
        CancellationToken cancellationToken)
    {
        if (permitLimit <= 0 || permitCount <= 0)
        {
            return permitLimit;
        }

        var now = timeProvider.GetUtcNow();
        var windowSeconds = (int)Math.Max(1, window.TotalSeconds);
        var unix = now.ToUnixTimeSeconds();
        var alignedUnix = unix - (unix % windowSeconds);
        var windowStart = DateTimeOffset.FromUnixTimeSeconds(alignedUnix);

        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                var row = await db.RateLimitCounters
                    .SingleOrDefaultAsync(r => r.PartitionKey == partitionKey, cancellationToken);

                if (row is null || row.WindowSeconds != windowSeconds || row.WindowStartUtc != windowStart)
                {
                    if (row is null)
                    {
                        row = new RateLimitCounter
                        {
                            PartitionKey = partitionKey,
                            WindowStartUtc = windowStart,
                            WindowSeconds = windowSeconds,
                            PermitCount = 0,
                        };
                        db.RateLimitCounters.Add(row);
                    }
                    else
                    {
                        row.WindowStartUtc = windowStart;
                        row.WindowSeconds = windowSeconds;
                        row.PermitCount = 0;
                    }
                }

                if (row.PermitCount + permitCount > permitLimit)
                {
                    await db.SaveChangesAsync(cancellationToken);
                    return -1;
                }

                row.PermitCount += permitCount;
                await db.SaveChangesAsync(cancellationToken);
                return permitLimit - row.PermitCount;
            }
            catch (DbUpdateConcurrencyException) when (attempt < 2)
            {
                db.ResetTracking();
            }
            catch (DbUpdateException ex) when (attempt < 2)
            {
                logger.LogDebug(ex, "Rate limit counter race for {PartitionKey}, retrying", partitionKey);
                db.ResetTracking();
            }
        }

        return -1;
    }
}