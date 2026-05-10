using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Employees;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Infrastructure.Persistence.Repositories;

public class EmployeeRepository(AppDbContext db)
    : BaseRepository<Employee>(db), IEmployeeRepository
{
    public async Task<IList<Employee>> GetBySalonAsync(Guid salonId, CancellationToken ct = default) =>
        await Db.Employees
            .Include(e => e.Schedules).ThenInclude(s => s.Breaks)
            .Include(e => e.Holidays)
            .Where(e => e.SalonId == salonId)
            .ToListAsync(ct);

    public async Task<Employee?> GetWithScheduleAsync(Guid employeeId, CancellationToken ct = default) =>
        await Db.Employees
            .Include(e => e.Schedules).ThenInclude(s => s.Breaks)
            .Include(e => e.Holidays)
            .FirstOrDefaultAsync(e => e.Id == employeeId, ct);

    public async Task<Employee?> GetByUserIdAsync(Guid userId, CancellationToken ct = default) =>
        await Db.Employees
            .Include(e => e.Schedules).ThenInclude(s => s.Breaks)
            .Include(e => e.Holidays)
            .FirstOrDefaultAsync(e => e.UserId == userId, ct);
}
