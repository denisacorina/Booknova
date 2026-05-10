using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Infrastructure.Persistence.Repositories;

public class ServiceCategoryRepository(AppDbContext db)
    : BaseRepository<ServiceCategory>(db), IServiceCategoryRepository
{
    public async Task<ServiceCategory?> GetBySalonAndNameAsync(Guid salonId, string name, CancellationToken ct = default)
    {
        var normalized = name.Trim().ToLowerInvariant();
        return await Db.ServiceCategories
            .FirstOrDefaultAsync(category =>
                category.SalonId == salonId &&
                category.Name.ToLower() == normalized, ct);
    }

    public async Task<IReadOnlyDictionary<Guid, ServiceCategory>> GetByIdsAsync(
        IEnumerable<Guid> ids,
        CancellationToken ct = default)
    {
        var idList = ids.Distinct().ToList();
        return await Db.ServiceCategories
            .Where(category => idList.Contains(category.Id))
            .ToDictionaryAsync(category => category.Id, ct);
    }
}
