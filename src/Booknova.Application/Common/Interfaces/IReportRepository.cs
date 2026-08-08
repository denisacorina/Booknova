using Booknova.Application.Reports.Queries.GetRevenueReport;
using Booknova.Application.Reports.Queries.GetClientRetentionReport;

namespace Booknova.Application.Common.Interfaces;

public interface IReportRepository
{
    Task<RevenueReportDto> GetRevenueReportAsync(Guid tenantId, DateOnly from, DateOnly to, CancellationToken ct = default);
    Task<ClientRetentionReportDto> GetClientRetentionReportAsync(Guid tenantId, CancellationToken ct = default);
}
