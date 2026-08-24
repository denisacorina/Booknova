using Booknova.SharedContracts.Integration;

namespace Booknova.SharedContracts.Bookings;

public sealed record BookingStatusChangedV1(
    Guid BookingId,
    Guid TenantId,
    Guid SalonId,
    Guid ClientId,
    string Status) : IIntegrationEvent;
