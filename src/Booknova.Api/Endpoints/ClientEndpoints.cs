using Booknova.Application.Clients.Commands.AddClientNote;
using Booknova.Application.Clients.Commands.CreateClient;
using Booknova.Application.Clients.Commands.SetClientPreference;
using Booknova.Application.Clients.Commands.UpdateClient;
using Booknova.Application.Clients.Queries.GetClientBookings;
using Booknova.Application.Clients.Queries.GetClientDetails;
using Booknova.Application.Clients.Queries.GetClients;
using Booknova.Application.Clients.Queries.GetMyBookings;
using Booknova.Application.Clients.Queries.SearchClients;
using Booknova.Application.Common.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Booknova.Api.Endpoints;

public static class ClientEndpoints
{
    public static WebApplication MapClientEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/clients")
            .WithTags("Clients")
            .RequireAuthorization();

        group.MapGet("/", async (ISender sender) =>
        {
            var result = await sender.Send(new GetClientsQuery());
            return result.ToHttpResult();
        })
        .WithName("GetClients");

        group.MapPost("/", async (CreateClientCommand command, ISender sender) =>
        {
            var result = await sender.Send(command);
            return result.Status == Ardalis.Result.ResultStatus.Ok
                ? Results.Created($"/api/clients/{result.Value.Id}", result.Value)
                : result.ToHttpResult();
        })
        .WithName("CreateClient");

        group.MapGet("/search", async ([FromQuery(Name = "q")] string? query, ISender sender) =>
        {
            var result = await sender.Send(new SearchClientsQuery(query ?? string.Empty));
            return result.ToHttpResult();
        })
        .WithName("SearchClients");

        group.MapGet("/{id:guid}/bookings", async (Guid id, ISender sender) =>
        {
            var result = await sender.Send(new GetClientBookingsQuery(id));
            return result.ToHttpResult();
        })
        .WithName("GetClientBookings");

        group.MapGet("/{id:guid}", async (Guid id, ISender sender) =>
        {
            var result = await sender.Send(new GetClientDetailsQuery(id));
            return result.ToHttpResult();
        })
        .WithName("GetClientDetails");

        group.MapPost("/{id:guid}/notes", async (Guid id, AddClientNoteRequest request, ISender sender) =>
        {
            var result = await sender.Send(new AddClientNoteCommand(id, request.Content));
            return result.ToHttpResult();
        })
        .WithName("AddClientNote");

        group.MapPut("/{id:guid}/preferences/{key}", async (Guid id, string key, SetClientPreferenceRequest request, ISender sender) =>
        {
            var result = await sender.Send(new SetClientPreferenceCommand(id, key, request.Value));
            return result.ToHttpResult();
        })
        .WithName("SetClientPreference");

        group.MapPatch("/{id:guid}", async (Guid id, UpdateClientRequest request, ISender sender) =>
        {
            var result = await sender.Send(new UpdateClientCommand(
                id, request.VipLevel, request.Blacklist, request.BlacklistReason));
            return result.ToHttpResult();
        })
        .WithName("UpdateClient");

        app.MapGet("/api/client/my-bookings", async (ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetMyBookingsQuery(), ct);
            return result.ToHttpResult();
        })
        .RequireAuthorization()
        .WithTags("Client Portal");

        app.MapGet("/api/client/profile", async (ICurrentUserService currentUser, IClientRepository clientRepo, CancellationToken ct) =>
        {
            var email = currentUser.Email;
            Guid? clientId = null;
            if (!string.IsNullOrWhiteSpace(email))
            {
                var client = await clientRepo.GetByEmailAsync(email, ct);
                clientId = client?.Id;
            }
            return Results.Ok(new { Email = email, UserId = currentUser.UserId, ClientId = clientId });
        })
        .RequireAuthorization()
        .WithTags("Client Portal");

        return app;
    }

    private record UpdateClientRequest(string? VipLevel, bool? Blacklist, string? BlacklistReason);
    private record AddClientNoteRequest(string Content);
    private record SetClientPreferenceRequest(string Value);
}
