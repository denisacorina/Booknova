using Booknova.Application.Services.Commands.CreateService;
using Booknova.Application.Services.Commands.SetServiceStatus;
using Booknova.Application.Services.Commands.UpdateService;
using Booknova.Application.Services.Queries.GetServices;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Booknova.Api.Endpoints;

public static class ServiceEndpoints
{
    public static WebApplication MapServiceEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/services")
            .WithTags("Services")
            .RequireAuthorization();

        group.MapGet("/", async ([FromQuery] Guid salonId, ISender sender) =>
        {
            var result = await sender.Send(new GetServicesQuery(salonId));
            return result.ToHttpResult();
        })
        .WithName("GetServices");

        group.MapPost("/", async (CreateServiceCommand command, ISender sender) =>
        {
            var result = await sender.Send(command);
            return result.Status == Ardalis.Result.ResultStatus.Ok
                ? Results.Created($"/api/services/{result.Value.Id}", result.Value)
                : result.ToHttpResult();
        })
        .WithName("CreateService");

        group.MapPatch("/{id:guid}", async (Guid id, UpdateServiceRequest request, ISender sender) =>
        {
            var result = await sender.Send(new UpdateServiceCommand(
                id,
                request.Name,
                request.Category,
                request.DurationMinutes,
                request.Price,
                request.Description,
                request.BufferMinutes));

            return result.ToHttpResult();
        })
        .WithName("UpdateService");

        group.MapPost("/{id:guid}/status", async (Guid id, SetServiceStatusRequest request, ISender sender) =>
        {
            var result = await sender.Send(new SetServiceStatusCommand(id, request.IsActive));
            return result.ToHttpResult();
        })
        .WithName("SetServiceStatus");

        return app;
    }

    public sealed record UpdateServiceRequest(
        string Name,
        string Category,
        int DurationMinutes,
        decimal Price,
        string? Description,
        int BufferMinutes);

    public sealed record SetServiceStatusRequest(bool IsActive);
}
