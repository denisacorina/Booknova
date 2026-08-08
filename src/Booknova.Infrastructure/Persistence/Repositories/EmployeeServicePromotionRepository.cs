using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Marketplace;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Infrastructure.Persistence.Repositories;

public class EmployeeServicePromotionRepository(AppDbContext db)
    : BaseRepository<EmployeeServicePromotion>(db), IEmployeePromotionRepository
{
    public async Task<IList<EmployeeServicePromotion>> GetByEmployeeAsync(
        Guid employeeId, CancellationToken ct = default) =>
        await Db.Set<EmployeeServicePromotion>()
            .AsNoTracking()
            .Where(p => p.EmployeeId == employeeId)
            .OrderByDescending(p => p.StartsAt)
            .ToListAsync(ct);
}
