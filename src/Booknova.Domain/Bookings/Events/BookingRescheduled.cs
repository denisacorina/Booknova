using Booknova.Domain.Bookings.ValueObjects;
using Booknova.SharedKernel;

namespace Booknova.Domain.Bookings.Events;

public sealed record BookingRescheduled(
    Guid BookingId, Guid TenantId,
    TimeSlot OldTimeSlot, TimeSlot NewTimeSlot) : DomainEvent;
