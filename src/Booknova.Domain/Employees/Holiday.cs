using Booknova.SharedKernel;

namespace Booknova.Domain.Employees;

public class Holiday : TenantEntity
{
    public Guid EmployeeId { get; private set; }
    public DateOnly Date { get; private set; }
    public string? Note { get; private set; }

    protected Holiday() { }

    internal Holiday(Guid employeeId, Guid tenantId, DateOnly date, string? note)
        : base(tenantId)
    {
        EmployeeId = employeeId;
        Date = date;
        Note = note;
    }
}
