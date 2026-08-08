using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Packages;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Infrastructure.Persistence.Repositories;

public class ClientPackageRepository(AppDbContext db)
    : BaseRepository<ClientPackage>(db), IClientPackageRepository
{
    public async Task<ClientPackage?> GetWithDetailsAsync(Guid id, CancellationToken ct = default) =>
        await Db.Set<ClientPackage>()
            .Include(p => p.Reservations)
            .Include(p => p.FreezePeriods)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IList<ClientPackage>> GetByClientAsync(Guid clientId, CancellationToken ct = default) =>
        await Db.Set<ClientPackage>()
            .Include(p => p.Reservations)
            .Include(p => p.FreezePeriods)
            .Where(p => p.ClientId == clientId && p.IsActive)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync(ct);
}

