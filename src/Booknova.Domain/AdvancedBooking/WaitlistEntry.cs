using Booknova.SharedKernel;

namespace Booknova.Domain.AdvancedBooking;

public class WaitlistEntry : TenantAggregateRoot
{
    public Guid SalonId { get; private set; }
    public Guid? EmployeeId { get; private set; }
    public Guid? ServiceId { get; private set; }
    public Guid ClientId { get; private set; }
    public DateOnly Date { get; private set; }
    public bool IsNotified { get; private set; }
    public bool IsAccepted { get; private set; }
    public DateTime? NotifiedAt { get; private set; }
    public DateTime? ExpiresAt { get; private set; }

    protected WaitlistEntry() { }

    public WaitlistEntry(Guid tenantId, Guid salonId, Guid? employeeId, Guid? serviceId, Guid clientId, DateOnly date)
        : base(tenantId)
    {
        SalonId = salonId;
        EmployeeId = employeeId;
        ServiceId = serviceId;
        ClientId = clientId;
        Date = date;
    }

    public void MarkNotified(TimeSpan? expiresIn = null)
    {
        IsNotified = true;
        NotifiedAt = DateTime.UtcNow;
        ExpiresAt = DateTime.UtcNow.Add(expiresIn ?? TimeSpan.FromHours(24));
        SetUpdatedAt();
    }

    public void MarkAccepted()
    {
        IsAccepted = true;
        SetUpdatedAt();
    }
}
