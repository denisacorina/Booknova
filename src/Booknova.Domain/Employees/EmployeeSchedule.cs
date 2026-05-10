using Booknova.SharedKernel;

namespace Booknova.Domain.Employees;

public class EmployeeSchedule : TenantEntity
{
    public Guid EmployeeId { get; private set; }
    public Guid LocationId { get; private set; }
    public DayOfWeek Day { get; private set; }
    public TimeOnly StartsAt { get; private set; }
    public TimeOnly EndsAt { get; private set; }

    private readonly List<Break> _breaks = [];
    public IReadOnlyList<Break> Breaks => _breaks.AsReadOnly();

    protected EmployeeSchedule() { }

    internal EmployeeSchedule(Guid employeeId, Guid tenantId, Guid locationId, DayOfWeek day, TimeOnly start, TimeOnly end)
        : base(tenantId)
    {
        EmployeeId = employeeId;
        LocationId = locationId;
        Day = day;
        StartsAt = start;
        EndsAt = end;
    }

    public void AddBreak(TimeOnly start, TimeOnly end) =>
        _breaks.Add(new Break(Id, TenantId, start, end));

    public void RemoveBreak(Guid breakId) =>
        _breaks.RemoveAll(b => b.Id == breakId);
}
