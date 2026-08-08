using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Reports.Queries.GetClientRetentionReport;

public sealed class GetClientRetentionReportQueryHandler(
    IReportRepository reportRepository,
    ICurrentTenantService currentTenant)
    : IRequestHandler<GetClientRetentionReportQuery, Result<ClientRetentionReportDto>>
{
    public async Task<Result<ClientRetentionReportDto>> Handle(GetClientRetentionReportQuery request, CancellationToken ct)
    {
        var tenantId = currentTenant.GetTenantIdOrThrow();
        var dto = await reportRepository.GetClientRetentionReportAsync(tenantId, ct);
        return Result.Success(dto);
    }
}
