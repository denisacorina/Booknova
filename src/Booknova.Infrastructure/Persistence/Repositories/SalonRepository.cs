using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Salons;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Infrastructure.Persistence.Repositories;

public class SalonRepository(AppDbContext db)
    : BaseRepository<Salon>(db), ISalonRepository
{
    public async Task<Salon?> GetWithLocationsAsync(Guid salonId, CancellationToken ct = default) =>
        await Db.Salons
            .Include(s => s.Locations)
            .FirstOrDefaultAsync(s => s.Id == salonId, ct);

    public async Task<Salon?> GetBySlugAsync(string slug, CancellationToken ct = default) =>
        await Db.Salons
            .Include(s => s.Locations)
            .FirstOrDefaultAsync(s => s.Name == slug, ct);

    public async Task<IList<Salon>> GetByTenantAsync(Guid tenantId, CancellationToken ct = default) =>
        await Db.Salons
            .Include(s => s.Locations)
            .Where(s => s.TenantId == tenantId && s.IsActive)
            .OrderBy(s => s.Name)
            .ToListAsync(ct);
}
