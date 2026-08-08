using Booknova.Application.Common.Interfaces;
using Booknova.Domain.AuditLogs;

namespace Booknova.Infrastructure.Audit;

public class AuditLogService(IAuditLogRepository auditLogRepository, IUnitOfWork unitOfWork)
    : IAuditLogService
{
    public async Task LogAsync(
        Guid tenantId,
        Guid? userId,
        string? userEmail,
        string action,
        string entityType,
        string entityId,
        string? oldValues = null,
        string? newValues = null,
        string? ipAddress = null,
        string? userAgent = null,
        CancellationToken ct = default)
    {
        var log = new AuditLog(
            tenantId,
            userId,
            userEmail,
            action,
            entityType,
            entityId,
            oldValues,
            newValues,
            ipAddress,
            userAgent);

        await auditLogRepository.AddAsync(log, ct);
        await unitOfWork.SaveChangesAsync(ct);
    }
}
