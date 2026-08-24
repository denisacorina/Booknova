using Booknova.SharedContracts.Integration;

namespace Booknova.SharedContracts.Bookings;

public sealed record ClientPackageBookingActionV1(
    Guid BookingId,
    Guid TenantId,
    Guid PackageId,
    DateOnly BookingDate,
    string Action) : IIntegrationEvent;
