using Booknova.Application.Reports.Queries.GetReportSummary;
using Booknova.Application.Reports.Queries.GetRevenueReport;
using Booknova.Application.Reports.Queries.GetClientRetentionReport;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Booknova.Api.Endpoints;

public static class ReportEndpoints
{
    public static void MapReportEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/reports").RequireAuthorization();

        // Legacy summary endpoint (kept for backward compat)
        group.MapGet("/summary", async (
            [FromQuery] Guid salonId,
            [FromQuery] DateOnly from,
            [FromQuery] DateOnly to,
            ISender sender,
            CancellationToken ct) =>
        {
            var result = await sender.Send(new GetReportSummaryQuery(salonId, from, to), ct);
            return result.ToHttpResult();
        });

        // Revenue analytics report
        group.MapGet("/revenue", async (
            [FromQuery] DateOnly from,
            [FromQuery] DateOnly to,
            ISender sender,
            CancellationToken ct) =>
        {
            var result = await sender.Send(new GetRevenueReportQuery(from, to), ct);
            return result.ToHttpResult();
        })
        .WithName("GetRevenueReport");

        // Client retention report (last 90 days)
        group.MapGet("/retention", async (
            ISender sender,
            CancellationToken ct) =>
        {
            var result = await sender.Send(new GetClientRetentionReportQuery(), ct);
            return result.ToHttpResult();
        })
        .WithName("GetClientRetentionReport");
    }
}
