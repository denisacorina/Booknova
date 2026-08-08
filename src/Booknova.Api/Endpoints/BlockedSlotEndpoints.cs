using Booknova.Application.Calendar.Commands.CreateBlockedSlot;
using Booknova.Application.Calendar.Commands.DeleteBlockedSlot;
using Booknova.Application.Calendar.Queries.GetBlockedSlots;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Booknova.Api.Endpoints;

public static class BlockedSlotEndpoints
{
    public static WebApplication MapBlockedSlotEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/blocked-slots")
            .WithTags("BlockedSlots")
            .RequireAuthorization();

        group.MapGet("/", async (
            [FromQuery] Guid salonId,
            [FromQuery] DateOnly date,
            ISender sender) =>
        {
            var result = await sender.Send(new GetBlockedSlotsQuery(salonId, date));
            return result.ToHttpResult();
        })
        .WithName("GetBlockedSlots");

        group.MapPost("/", async (CreateBlockedSlotCommand command, ISender sender) =>
        {
            var result = await sender.Send(command);
            return result.Status == Ardalis.Result.ResultStatus.Ok
                ? Results.Created($"/api/blocked-slots/{result.Value.Id}", result.Value)
                : result.ToHttpResult();
        })
        .WithName("CreateBlockedSlot");

        group.MapDelete("/{id:guid}", async (Guid id, ISender sender) =>
        {
            var result = await sender.Send(new DeleteBlockedSlotCommand(id));
            return result.ToHttpResult();
        })
        .WithName("DeleteBlockedSlot");

        return app;
    }
}
