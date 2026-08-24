using Booknova.SharedContracts.Integration;

namespace Booknova.SharedContracts.Bookings;

public sealed record ClientBookingNoteRequestedV1(
    Guid BookingId,
    Guid TenantId,
    Guid ClientId,
    Guid AuthorUserId,
    string Note) : IIntegrationEvent;
