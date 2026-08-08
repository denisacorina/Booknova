using Booknova.Application.Marketing.Commands.CancelCampaign;
using Booknova.Application.Marketing.Commands.CreateCampaign;
using Booknova.Application.Marketing.Queries.GetCampaigns;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Booknova.Api.Endpoints;

public static class CampaignEndpoints
{
    public static WebApplication MapCampaignEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/campaigns")
            .WithTags("Campaigns")
            .RequireAuthorization();

        group.MapGet("/", async (ISender sender) =>
        {
            var result = await sender.Send(new GetCampaignsQuery());
            return result.ToHttpResult();
        })
        .WithName("GetCampaigns");

        group.MapPost("/", async (CreateCampaignCommand command, ISender sender) =>
        {
            var result = await sender.Send(command);
            return result.Status == Ardalis.Result.ResultStatus.Ok
                ? Results.Created($"/api/campaigns/{result.Value}", new { id = result.Value })
                : result.ToHttpResult();
        })
        .WithName("CreateCampaign");

        group.MapDelete("/{id:guid}", async (Guid id, ISender sender) =>
        {
            var result = await sender.Send(new CancelCampaignCommand(id));
            return result.ToHttpResult();
        })
        .WithName("CancelCampaign");

        return app;
    }
}
