using Booknova.SharedKernel;

namespace Booknova.Domain.AdvancedBooking;

public class RecurringBookingTemplate : TenantAggregateRoot
{
    public Guid SalonId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public Guid ClientId { get; private set; }
    public Guid ServiceId { get; private set; }
    public DayOfWeek DayOfWeek { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public int DurationMinutes { get; private set; }
    public int Occurrences { get; private set; }

    protected RecurringBookingTemplate() { }

    public RecurringBookingTemplate(Guid tenantId, Guid salonId, Guid employeeId, Guid clientId, Guid serviceId, DayOfWeek dayOfWeek, TimeOnly startTime, int durationMinutes, int occurrences)
        : base(tenantId)
    {
        SalonId = salonId;
        EmployeeId = employeeId;
        ClientId = clientId;
        ServiceId = serviceId;
        DayOfWeek = dayOfWeek;
        StartTime = startTime;
        DurationMinutes = durationMinutes;
        Occurrences = Math.Max(1, occurrences);
    }

    public void DecrementOccurrence()
    {
        if (Occurrences > 0)
        {
            Occurrences--;
            SetUpdatedAt();
        }
    }
}
