using Booknova.Domain.Import;

namespace Booknova.Application.Common.Interfaces;

public interface IImportSessionRepository : IRepository<ImportSession>
{
    Task<ImportSession?> GetByTenantAsync(Guid sessionId, Guid tenantId, CancellationToken ct = default);
}
