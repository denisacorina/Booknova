using Booknova.Application.Salons.Commands.CreateSalon;
using Booknova.Application.Salons.Commands.UpdateSalon;
using Booknova.Application.Salons.Queries.GetSalonProfile;
using Booknova.Application.Salons.Queries.GetSalons;
using MediatR;

namespace Booknova.Api.Endpoints;

public static class SalonEndpoints
{
    public static WebApplication MapSalonEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/salons")
            .WithTags("Salons")
            .RequireAuthorization();

        group.MapGet("/", async (ISender sender) =>
        {
            var result = await sender.Send(new GetSalonsQuery());
            return result.ToHttpResult();
        })
        .WithName("GetSalons");

        group.MapPost("/", async (CreateSalonCommand command, ISender sender) =>
        {
            var result = await sender.Send(command);
            return result.Status == Ardalis.Result.ResultStatus.Ok
                ? Results.Created($"/api/salons/{result.Value}", new { id = result.Value })
                : result.ToHttpResult();
        })
        .WithName("CreateSalon");

        group.MapGet("/{id:guid}", async (Guid id, ISender sender) =>
        {
            var result = await sender.Send(new GetSalonProfileQuery(id));
            return result.ToHttpResult();
        })
        .WithName("GetSalonProfile");

        group.MapPatch("/{id:guid}", async (Guid id, UpdateSalonRequest body, ISender sender) =>
        {
            var result = await sender.Send(new UpdateSalonCommand(
                id, body.Name, body.Description, body.Website, body.ContactEmail, body.Phone,
                body.RequiresAdvancePayment, body.AdvancePaymentAmount));
            return result.ToHttpResult();
        })
        .WithName("UpdateSalon");

        return app;
    }
}

public sealed record UpdateSalonRequest(
    string Name,
    string? Description,
    string? Website,
    string? ContactEmail,
    string? Phone,
    bool RequiresAdvancePayment = false,
    decimal AdvancePaymentAmount = 0);
