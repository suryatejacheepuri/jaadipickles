using System.Text.Json;
using FoodCommerce.Application.Common;
using FoodCommerce.Domain.Platform;

namespace FoodCommerce.Infrastructure.Catalog;

internal static class OutboxWriter
{
    public static void Enqueue<T>(IApplicationDbContext db, string type, T payload, ClientContext client, DateTimeOffset now) =>
        db.OutboxMessages.Add(new OutboxMessage
        {
            Id = Guid.NewGuid(),
            Type = type,
            PayloadJson = JsonSerializer.Serialize(payload),
            CorrelationId = client.CorrelationId,
            OccurredAtUtc = now,
        });
}