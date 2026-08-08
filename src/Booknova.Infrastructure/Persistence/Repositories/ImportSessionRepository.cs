using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Import;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Infrastructure.Persistence.Repositories;

public class ImportSessionRepository(AppDbContext db) : BaseRepository<ImportSession>(db), IImportSessionRepository
{
    public async Task<ImportSession?> GetByTenantAsync(Guid sessionId, Guid tenantId, CancellationToken ct = default) =>
        await Db.Set<ImportSession>()
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.TenantId == tenantId, ct);
}
