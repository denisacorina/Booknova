using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Reports.Queries.GetRevenueReport;

public sealed class GetRevenueReportQueryHandler(
    IReportRepository reportRepository,
    ICurrentTenantService currentTenant)
    : IRequestHandler<GetRevenueReportQuery, Result<RevenueReportDto>>
{
    public async Task<Result<RevenueReportDto>> Handle(GetRevenueReportQuery request, CancellationToken ct)
    {
        var tenantId = currentTenant.GetTenantIdOrThrow();
        var dto = await reportRepository.GetRevenueReportAsync(tenantId, request.From, request.To, ct);
        return Result.Success(dto);
    }
}
