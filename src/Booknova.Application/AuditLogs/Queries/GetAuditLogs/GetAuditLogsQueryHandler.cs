using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.AuditLogs.Queries.GetAuditLogs;

public sealed class GetAuditLogsQueryHandler(
    IAuditLogRepository auditLogRepository,
    ICurrentTenantService currentTenant)
    : IRequestHandler<GetAuditLogsQuery, Result<IReadOnlyList<AuditLogDto>>>
{
    public async Task<Result<IReadOnlyList<AuditLogDto>>> Handle(
        GetAuditLogsQuery request, CancellationToken ct)
    {
        var tenantId = currentTenant.GetTenantIdOrThrow();

        var logs = await auditLogRepository.GetByTenantAsync(
            tenantId, request.Page, request.PageSize, ct);

        var dtos = logs.Select(l => new AuditLogDto(
            l.Id,
            l.TenantId,
            l.UserId,
            l.UserEmail,
            l.Action,
            l.EntityType,
            l.EntityId,
            l.OldValues,
            l.NewValues,
            l.IpAddress,
            l.UserAgent,
            l.OccurredAt)).ToList();

        return Result.Success<IReadOnlyList<AuditLogDto>>(dtos);
    }
}
