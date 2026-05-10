using Booknova.Domain.Bookings.ValueObjects;
using Booknova.Domain.Calendar.Events;
using Booknova.SharedKernel;

namespace Booknova.Domain.Calendar;

public class BlockedSlot : TenantEntity
{
    public Guid SalonId { get; private set; }
    public Guid? EmployeeId { get; private set; }
    public TimeSlot TimeSlot { get; private set; } = null!;
    public string? Reason { get; private set; }

    protected BlockedSlot() { }

    public BlockedSlot(Guid tenantId, Guid salonId, Guid? employeeId, TimeSlot timeSlot, string? reason)
        : base(tenantId)
    {
        SalonId = salonId;
        EmployeeId = employeeId;
        TimeSlot = timeSlot;
        Reason = reason;
        AddDomainEvent(new SlotBlocked(Id, tenantId, salonId, employeeId, timeSlot));
    }
}
