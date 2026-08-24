using Booknova.SharedContracts.Integration;

namespace Booknova.SharedContracts.Bookings;

public sealed record BookingCancelledV1(
    Guid BookingId,
    Guid TenantId,
    Guid SalonId,
    Guid ClientId,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    string Reason) : IIntegrationEvent;
