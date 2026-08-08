using Booknova.Domain.Bookings.ValueObjects;
using Booknova.Domain.Shared.ValueObjects;
using Booknova.SharedKernel;

namespace Booknova.Domain.Bookings;

public class BookingSlot : TenantEntity
{
    public Guid BookingId { get; private set; }
    public Guid ServiceId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public TimeSlot TimeSlot { get; private set; } = null!;
    public Money Price { get; private set; } = null!;

    protected BookingSlot() { }

    internal BookingSlot(Guid bookingId, Guid tenantId, Guid serviceId, Guid employeeId, TimeSlot timeSlot, Money price)
        : base(tenantId)
    {
        BookingId = bookingId;
        ServiceId = serviceId;
        EmployeeId = employeeId;
        TimeSlot = timeSlot;
        Price = price;
    }

    internal void Reschedule(Guid employeeId, TimeSlot timeSlot)
    {
        EmployeeId = employeeId;
        TimeSlot = timeSlot;
        SetUpdatedAt();
    }

    internal void Reprice(Money price)
    {
        Price = price;
        SetUpdatedAt();
    }
}
