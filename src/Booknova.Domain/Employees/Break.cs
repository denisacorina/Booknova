using Booknova.SharedKernel;

namespace Booknova.Domain.Employees;

public class Break : TenantEntity
{
    public Guid ScheduleId { get; private set; }
    public TimeOnly StartsAt { get; private set; }
    public TimeOnly EndsAt { get; private set; }

    protected Break() { }

    internal Break(Guid scheduleId, Guid tenantId, TimeOnly start, TimeOnly end)
        : base(tenantId)
    {
        ScheduleId = scheduleId;
        StartsAt = start;
        EndsAt = end;
    }
}
