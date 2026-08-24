using Booknova.SharedContracts.Integration;

namespace Booknova.SharedContracts.Bookings;

public sealed record BookingCreatedV1(
    Guid BookingId,
    Guid TenantId,
    Guid SalonId,
    Guid LocationId,
    Guid EmployeeId,
    Guid ClientId,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    decimal TotalAmount,
    string Currency) : IIntegrationEvent;
