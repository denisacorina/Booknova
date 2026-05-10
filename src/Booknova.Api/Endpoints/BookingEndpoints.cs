using Booknova.Application.Bookings.Commands.CancelBooking;
using Booknova.Application.Bookings.Commands.CreateBooking;
using Booknova.Application.Bookings.Commands.CreateHold;
using Booknova.Application.Bookings.Commands.ReleaseHold;
using Booknova.Application.Bookings.Commands.RescheduleBooking;
using Booknova.Application.Bookings.Commands.UpdateBookingStatus;
using Booknova.Application.Bookings.Queries.GetAvailableSlots;
using Booknova.Application.Bookings.Queries.GetBookings;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Booknova.Api.Endpoints;

public static class BookingEndpoints
{
    public static WebApplication MapBookingEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/bookings")
            .WithTags("Bookings")
            .RequireAuthorization();

        group.MapGet("/", async (
            [FromQuery] Guid salonId,
            [FromQuery] DateOnly date,
            ISender sender) =>
        {
            var result = await sender.Send(new GetBookingsQuery(salonId, date));
            return result.ToHttpResult();
        })
        .WithName("GetBookings");

        group.MapGet("/available-slots", async (
            [FromQuery] Guid employeeId,
            [FromQuery] Guid? serviceId,
            [FromQuery] Guid[]? serviceIds,
            [FromQuery] DateOnly date,
            ISender sender) =>
        {
            var result = await sender.Send(new GetAvailableSlotsQuery(employeeId, serviceId, serviceIds?.ToList(), date));
            return result.ToHttpResult();
        })
        .WithName("GetAvailableSlots");

        group.MapPost("/", async (CreateBookingCommand command, ISender sender) =>
        {
            var result = await sender.Send(command);
            return result.Status == Ardalis.Result.ResultStatus.Ok
                ? Results.Created($"/api/bookings/{result.Value}", new { id = result.Value })
                : result.ToHttpResult();
        })
        .WithName("CreateBooking");

        group.MapDelete("/{id:guid}", async (
            Guid id,
            [FromQuery] string? reason,
            ISender sender) =>
        {
            var result = await sender.Send(new CancelBookingCommand(
                id,
                string.IsNullOrWhiteSpace(reason) ? "Cancelled by user" : reason));

            return result.ToHttpResult();
        })
        .WithName("CancelBooking");

        group.MapPost("/{id:guid}/status", async (
            Guid id,
            UpdateBookingStatusRequest request,
            ISender sender) =>
        {
            var result = await sender.Send(new UpdateBookingStatusCommand(id, request.Status));
            return result.ToHttpResult();
        })
        .WithName("UpdateBookingStatus");

        group.MapPatch("/{id:guid}/reschedule", async (
            Guid id,
            RescheduleBookingRequest request,
            ISender sender) =>
        {
            var result = await sender.Send(new RescheduleBookingCommand(
                id,
                request.EmployeeId,
                request.StartsAt,
                request.EndsAt));

            return result.ToHttpResult();
        })
        .WithName("RescheduleBooking");

        group.MapPost("/holds", async (CreateHoldRequest request, ISender sender) =>
        {
            var result = await sender.Send(new CreateHoldCommand(
                request.EmployeeId,
                request.ServiceId,
                request.StartsAt,
                request.EndsAt,
                request.SessionKey));

            return result.Status == Ardalis.Result.ResultStatus.Ok
                ? Results.Created($"/api/bookings/holds/{result.Value}", new { id = result.Value })
                : result.ToHttpResult();
        })
        .WithName("CreateHold");

        group.MapDelete("/holds/{sessionKey}", async (string sessionKey, ISender sender) =>
        {
            var result = await sender.Send(new ReleaseHoldCommand(sessionKey));
            return result.ToHttpResult();
        })
        .WithName("ReleaseHold");

        return app;
    }

    public sealed record UpdateBookingStatusRequest(string Status);
    public sealed record RescheduleBookingRequest(Guid EmployeeId, DateTime StartsAt, DateTime EndsAt);
    public sealed record CreateHoldRequest(Guid EmployeeId, Guid ServiceId, DateTime StartsAt, DateTime EndsAt, string SessionKey);
}
