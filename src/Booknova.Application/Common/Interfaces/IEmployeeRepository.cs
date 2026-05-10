using Booknova.Domain.Employees;

namespace Booknova.Application.Common.Interfaces;

public interface IEmployeeRepository : IRepository<Employee>
{
    Task<IList<Employee>> GetBySalonAsync(Guid salonId, CancellationToken ct = default);
    Task<Employee?> GetWithScheduleAsync(Guid employeeId, CancellationToken ct = default);
    Task<Employee?> GetByUserIdAsync(Guid userId, CancellationToken ct = default);
}
