namespace Booknova.Application.Common.Interfaces;

public interface IAuditLogService
{
    Task LogAsync(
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
        CancellationToken ct = default);
}
