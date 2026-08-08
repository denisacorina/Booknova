namespace Booknova.Application.AuditLogs.Queries.GetAuditLogs;

public sealed record AuditLogDto(
    Guid Id,
    Guid TenantId,
    Guid? UserId,
    string? UserEmail,
    string Action,
    string EntityType,
    string EntityId,
    string? OldValues,
    string? NewValues,
    string? IpAddress,
    string? UserAgent,
    DateTime OccurredAt);
