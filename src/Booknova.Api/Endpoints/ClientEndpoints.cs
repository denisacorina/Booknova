using Booknova.Application.Clients.Commands.AddClientNote;
using Booknova.Application.Clients.Commands.CreateClient;
using Booknova.Application.Clients.Commands.DeleteClientAccount;
using Booknova.Application.Clients.Commands.SetClientPreference;
using Booknova.Application.Clients.Commands.UpdateClient;
using Booknova.Application.Clients.Queries.GetClientBookings;
using Booknova.Application.Clients.Queries.GetClientDetails;
using Booknova.Application.Clients.Queries.GetClientExport;
using Booknova.Application.Clients.Queries.GetClients;
using Booknova.Application.Clients.Queries.GetMyBookings;
using Booknova.Application.Clients.Queries.GetReviewedBookingIds;
using Booknova.Application.Clients.Queries.GetSalonDiscovery;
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

        group.MapGet("/returning", async (
            ICurrentUserService currentUser,
            IEmployeeRepository employeeRepository,
            IClientRepository clientRepository,
            CancellationToken ct) =>
        {
            if (!currentUser.UserId.HasValue)
                return Results.Unauthorized();

            var employee = await employeeRepository.GetByUserIdAsync(currentUser.UserId.Value, ct);
            if (employee is null)
                return Results.NotFound(new { error = "Employee profile not found." });

            var clients = await clientRepository.GetByEmployeeBookingsAsync(employee.Id, ct);
            var items = clients
                .OrderBy(c => c.FullName)
                .Select(c => new
                {
                    c.Id,
                    FullName = c.FullName,
                    Email = c.Email?.Value,
                    Phone = c.Phone?.Value
                })
                .ToList();
            return Results.Ok(items);
        })
        .WithName("GetReturningClients");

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

        group.MapGet("/{id:guid}/export", async (Guid id, ISender sender) =>
        {
            var result = await sender.Send(new GetClientExportQuery(id));
            return result.ToHttpResult();
        })
        .WithName("ExportClientData");

        group.MapDelete("/{id:guid}/account", async (Guid id, ISender sender) =>
        {
            var result = await sender.Send(new DeleteClientAccountCommand(id));
            return result.Status == Ardalis.Result.ResultStatus.Ok
                ? Results.NoContent()
                : result.ToHttpResult();
        })
        .WithName("DeleteClientAccount");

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

        app.MapGet("/api/client/discovery", async (ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetSalonDiscoveryQuery(), ct);
            return result.ToHttpResult();
        })
        .RequireAuthorization()
        .WithTags("Client Portal");

        app.MapGet("/api/client/reviewed-bookings", async (ISender sender, CancellationToken ct) =>
        {
            var result = await sender.Send(new GetReviewedBookingIdsQuery(), ct);
            return result.ToHttpResult();
        })
        .RequireAuthorization()
        .WithTags("Client Portal");

        return app;
    }

    private record UpdateClientRequest(string? VipLevel, bool? Blacklist, string? BlacklistReason);
    private record AddClientNoteRequest(string Content);
    private record SetClientPreferenceRequest(string Value);
}
