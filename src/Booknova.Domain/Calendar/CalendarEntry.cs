using Booknova.Domain.Bookings.ValueObjects;
using Booknova.Domain.Calendar.Enums;
using Booknova.Domain.Calendar.Events;
using Booknova.Domain.Calendar.ValueObjects;
using Booknova.SharedKernel;

namespace Booknova.Domain.Calendar;

public class CalendarEntry : TenantEntity
{
    public Guid SalonId { get; private set; }
    public Guid? EmployeeId { get; private set; }
    public Guid? BookingId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public TimeSlot TimeSlot { get; private set; } = null!;
    public EntryType Type { get; private set; }
    public ColorCode Color { get; private set; } = ColorCode.Default;

    protected CalendarEntry() { }

    public CalendarEntry(Guid tenantId, Guid salonId, Guid? employeeId, string title, TimeSlot timeSlot, EntryType type, ColorCode color)
        : base(tenantId)
    {
        SalonId = salonId;
        EmployeeId = employeeId;
        Title = title;
        TimeSlot = timeSlot;
        Type = type;
        Color = color;
    }

    public static CalendarEntry FromBooking(Guid tenantId, Guid salonId, Guid employeeId, Guid bookingId, string title, TimeSlot timeSlot, ColorCode color)
    {
        var entry = new CalendarEntry(tenantId, salonId, employeeId, title, timeSlot, EntryType.Appointment, color);
        entry.BookingId = bookingId;
        return entry;
    }

    public void Move(TimeSlot newTimeSlot)
    {
        var oldSlot = TimeSlot;
        TimeSlot = newTimeSlot;
        SetUpdatedAt();
        AddDomainEvent(new AppointmentMoved(Id, TenantId, oldSlot, newTimeSlot));
    }

    public void UpdateColor(ColorCode color) { Color = color; SetUpdatedAt(); }
}
