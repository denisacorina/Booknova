namespace Booknova.SharedContracts.Integration;

public sealed record IntegrationEventEnvelope<TEvent>(
    Guid EventId,
    DateTimeOffset OccurredAtUtc,
    string CorrelationId,
    string EventType,
    int SchemaVersion,
    TEvent Data)
    where TEvent : IIntegrationEvent;
