using Booknova.SharedKernel;

namespace Booknova.Domain.Salons;

public class WorkingHours : TenantEntity
{
    public Guid LocationId { get; private set; }
    public DayOfWeek Day { get; private set; }
    public TimeOnly OpensAt { get; private set; }
    public TimeOnly ClosesAt { get; private set; }
    public bool IsOpen { get; private set; } = true;

    protected WorkingHours() { }

    internal WorkingHours(Guid locationId, Guid tenantId, DayOfWeek day, TimeOnly opens, TimeOnly closes)
        : base(tenantId)
    {
        LocationId = locationId;
        Day = day;
        OpensAt = opens;
        ClosesAt = closes;
    }

    public void MarkClosed() => IsOpen = false;

    public void MarkOpen(TimeOnly opens, TimeOnly closes)
    {
        IsOpen = true;
        OpensAt = opens;
        ClosesAt = closes;
    }
}
