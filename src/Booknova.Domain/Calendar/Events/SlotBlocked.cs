using Booknova.Domain.Bookings.ValueObjects;
using Booknova.SharedKernel;

namespace Booknova.Domain.Calendar.Events;

public sealed record SlotBlocked(
    Guid SlotId, Guid TenantId,
    Guid SalonId, Guid? EmployeeId,
    TimeSlot TimeSlot) : DomainEvent;
