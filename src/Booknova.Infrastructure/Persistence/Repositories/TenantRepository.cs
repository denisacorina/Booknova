using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Tenants;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Infrastructure.Persistence.Repositories;

public class TenantRepository(AppDbContext db)
    : BaseRepository<Tenant>(db), ITenantRepository
{
    public async Task<Tenant?> GetBySlugAsync(string slug, CancellationToken ct = default) =>
        await Db.Tenants.FirstOrDefaultAsync(t => t.Slug == slug, ct);
}
