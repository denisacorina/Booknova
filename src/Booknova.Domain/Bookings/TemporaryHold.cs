using Booknova.Domain.Bookings.ValueObjects;
using Booknova.SharedKernel;

namespace Booknova.Domain.Bookings;

public class TemporaryHold : TenantEntity
{
    public Guid EmployeeId { get; private set; }
    public Guid ServiceId { get; private set; }
    public TimeSlot TimeSlot { get; private set; } = null!;
    public string SessionKey { get; private set; } = string.Empty;
    public DateTime ExpiresAt { get; private set; }

    public bool IsExpired => DateTime.UtcNow > ExpiresAt;

    protected TemporaryHold() { }

    public TemporaryHold(Guid tenantId, Guid employeeId, Guid serviceId, TimeSlot timeSlot, string sessionKey, int holdMinutes = 10)
        : base(tenantId)
    {
        EmployeeId = employeeId;
        ServiceId = serviceId;
        TimeSlot = timeSlot;
        SessionKey = sessionKey;
        ExpiresAt = DateTime.UtcNow.AddMinutes(holdMinutes > 0 ? holdMinutes : 10);
    }
}
