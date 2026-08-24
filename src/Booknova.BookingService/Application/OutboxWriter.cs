using System.Text.Json;
using Booknova.BookingService.Persistence;
using Booknova.SharedContracts.Integration;

namespace Booknova.BookingService.Application;

public sealed class OutboxWriter(BookingDbContext db, CurrentRequestContext requestContext)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public void Add<TEvent>(Guid tenantId, string eventType, int schemaVersion, TEvent data)
        where TEvent : IIntegrationEvent
    {
        var occurredAt = DateTimeOffset.UtcNow;
        var envelope = new IntegrationEventEnvelope<TEvent>(
            Guid.NewGuid(),
            occurredAt,
            requestContext.CorrelationId,
            eventType,
            schemaVersion,
            data);

        db.OutboxMessages.Add(new OutboxMessage
        {
            Id = envelope.EventId,
            TenantId = tenantId,
            EventType = eventType,
            SchemaVersion = schemaVersion,
            CorrelationId = envelope.CorrelationId,
            Payload = JsonSerializer.Serialize(envelope, JsonOptions),
            OccurredAtUtc = occurredAt.UtcDateTime
        });
    }
}
