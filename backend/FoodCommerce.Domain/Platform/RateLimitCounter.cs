namespace FoodCommerce.Domain.Platform;

/// <summary>Fixed-window permit counter persisted for distributed rate limiting.</summary>
public sealed class RateLimitCounter
{
    public string PartitionKey { get; set; } = string.Empty;

    public DateTimeOffset WindowStartUtc { get; set; }

    public int PermitCount { get; set; }

    public int WindowSeconds { get; set; }
}