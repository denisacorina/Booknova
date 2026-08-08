using Booknova.Domain.AuditLogs;

namespace Booknova.Application.Common.Interfaces;

public interface IAuditLogRepository
{
    Task AddAsync(AuditLog log, CancellationToken ct = default);
    Task<IReadOnlyList<AuditLog>> GetByTenantAsync(Guid tenantId, int page, int pageSize, CancellationToken ct = default);
    Task<IReadOnlyList<AuditLog>> GetByEntityAsync(Guid tenantId, string entityType, string entityId, CancellationToken ct = default);
}
