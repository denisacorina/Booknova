using Booknova.Domain.Bookings.ValueObjects;
using Booknova.SharedKernel;

namespace Booknova.Domain.Calendar.Events;

public sealed record AppointmentMoved(
    Guid EntryId, Guid TenantId,
    TimeSlot OldSlot, TimeSlot NewSlot) : DomainEvent;
