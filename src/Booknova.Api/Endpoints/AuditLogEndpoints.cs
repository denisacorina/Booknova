using Booknova.Application.AuditLogs.Queries.GetAuditLogs;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Booknova.Api.Endpoints;

public static class AuditLogEndpoints
{
    public static WebApplication MapAuditLogEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/audit-logs")
            .WithTags("AuditLogs")
            .RequireAuthorization("AdminPolicy");

        group.MapGet("/", async (
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 50,
            ISender sender = default!) =>
        {
            var result = await sender.Send(new GetAuditLogsQuery(page, pageSize));
            return result.ToHttpResult();
        })
        .WithName("GetAuditLogs");

        return app;
    }
}
