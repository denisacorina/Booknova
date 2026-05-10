using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Infrastructure.Persistence.Repositories;

public class ServiceRepository(AppDbContext db)
    : BaseRepository<Service>(db), IServiceRepository
{
    public async Task<IList<Service>> GetBySalonAsync(Guid salonId, CancellationToken ct = default) =>
        await Db.Services
            .Where(s => s.SalonId == salonId)
            .OrderBy(s => s.Name)
            .ToListAsync(ct);
}
