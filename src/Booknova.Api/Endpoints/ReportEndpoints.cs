using Booknova.Application.Reports.Queries.GetReportSummary;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Booknova.Api.Endpoints;

public static class ReportEndpoints
{
    public static void MapReportEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/reports").RequireAuthorization();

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
    }
}
