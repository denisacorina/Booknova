using Ardalis.Result;
using MediatR;

namespace Booknova.Application.AuditLogs.Queries.GetAuditLogs;

public sealed record GetAuditLogsQuery(int Page = 1, int PageSize = 50)
    : IRequest<Result<IReadOnlyList<AuditLogDto>>>;
