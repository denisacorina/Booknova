using Booknova.Application.Packages.Commands.CreateClientPackage;
using Booknova.Application.Packages.Commands.CancelPackageFreeze;
using Booknova.Application.Packages.Commands.FreezeClientPackage;
using Booknova.Application.Packages.Commands.UpdatePackageFreeze;
using Booknova.Application.Packages.Queries.GetClientPackages;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Booknova.Api.Endpoints;

public static class PackageEndpoints
{
    public static WebApplication MapPackageEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/packages")
            .WithTags("Packages")
            .RequireAuthorization();

        group.MapGet("/client/{clientId:guid}", async (Guid clientId, ISender sender) =>
        {
            var result = await sender.Send(new GetClientPackagesQuery(clientId));
            return result.ToHttpResult();
        })
        .WithName("GetClientPackages");

        group.MapPost("/", async (CreateClientPackageRequest request, ISender sender) =>
        {
            var result = await sender.Send(new CreateClientPackageCommand(
                request.ClientId,
                request.SalonId,
                request.ServiceId,
                request.Title,
                request.TotalSessions,
                request.ValidityDays));
            return result.Status == Ardalis.Result.ResultStatus.Ok
                ? Results.Created($"/api/packages/{result.Value.Id}", result.Value)
                : result.ToHttpResult();
        })
        .WithName("CreateClientPackage");

        group.MapPost("/{id:guid}/freeze", async (Guid id, FreezePackageRequest request, ISender sender) =>
        {
            if (!DateOnly.TryParse(request.StartsOn, out var startsOn) ||
                !DateOnly.TryParse(request.EndsOn, out var endsOn))
            {
                return Results.BadRequest(new { error = "Invalid date format. Use yyyy-MM-dd." });
            }

            var result = await sender.Send(new FreezeClientPackageCommand(id, startsOn, endsOn, request.Reason));
            return result.ToHttpResult();
        })
        .WithName("FreezeClientPackage");

        group.MapPatch("/{id:guid}/freeze/{freezeId:guid}", async (Guid id, Guid freezeId, FreezePackageRequest request, ISender sender) =>
        {
            if (!DateOnly.TryParse(request.StartsOn, out var startsOn) ||
                !DateOnly.TryParse(request.EndsOn, out var endsOn))
            {
                return Results.BadRequest(new { error = "Invalid date format. Use yyyy-MM-dd." });
            }

            var result = await sender.Send(new UpdatePackageFreezeCommand(id, freezeId, startsOn, endsOn, request.Reason));
            return result.ToHttpResult();
        })
        .WithName("UpdateClientPackageFreeze");

        group.MapDelete("/{id:guid}/freeze/{freezeId:guid}", async (Guid id, Guid freezeId, ISender sender) =>
        {
            var result = await sender.Send(new CancelPackageFreezeCommand(id, freezeId));
            return result.ToHttpResult();
        })
        .WithName("CancelClientPackageFreeze");

        return app;
    }

    public sealed record CreateClientPackageRequest(
        Guid ClientId,
        Guid SalonId,
        Guid ServiceId,
        string Title,
        int TotalSessions,
        int ValidityDays);

    public sealed record FreezePackageRequest(string StartsOn, string EndsOn, string? Reason);
}
