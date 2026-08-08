using Booknova.Application.Common.Interfaces;
using Booknova.Domain.AuditLogs;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Infrastructure.Persistence.Repositories;

public class AuditLogRepository(AppDbContext db) : IAuditLogRepository
{
    public async Task AddAsync(AuditLog log, CancellationToken ct = default) =>
        await db.AuditLogs.AddAsync(log, ct);

    public async Task<IReadOnlyList<AuditLog>> GetByTenantAsync(
        Guid tenantId, int page, int pageSize, CancellationToken ct = default) =>
        await db.AuditLogs
            .Where(a => a.TenantId == tenantId)
            .OrderByDescending(a => a.OccurredAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync(ct);

    public async Task<IReadOnlyList<AuditLog>> GetByEntityAsync(
        Guid tenantId, string entityType, string entityId, CancellationToken ct = default) =>
        await db.AuditLogs
            .Where(a => a.TenantId == tenantId && a.EntityType == entityType && a.EntityId == entityId)
            .OrderByDescending(a => a.OccurredAt)
            .AsNoTracking()
            .ToListAsync(ct);
}
