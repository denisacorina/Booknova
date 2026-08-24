using Booknova.SharedContracts.Integration;

namespace Booknova.SharedContracts.Bookings;

public sealed record BookingRescheduledV1(
    Guid BookingId,
    Guid TenantId,
    Guid SalonId,
    Guid ClientId,
    Guid EmployeeId,
    DateTimeOffset PreviousStartsAtUtc,
    DateTimeOffset PreviousEndsAtUtc,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc) : IIntegrationEvent;
