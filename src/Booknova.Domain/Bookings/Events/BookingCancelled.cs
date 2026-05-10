using Booknova.Domain.Bookings.ValueObjects;
using Booknova.SharedKernel;

namespace Booknova.Domain.Bookings.Events;

public sealed record BookingCancelled(
    Guid BookingId, Guid TenantId,
    Guid EmployeeId, Guid ClientId,
    TimeSlot TimeSlot, string Reason) : DomainEvent;
