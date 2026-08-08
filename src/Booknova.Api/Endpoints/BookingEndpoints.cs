using Booknova.Application.Bookings.Commands.CancelBooking;
using Booknova.Application.Bookings.Commands.CreateBooking;
using Booknova.Application.Bookings.Commands.RescheduleBooking;
using Booknova.Application.Bookings.Commands.StartBooking;
using Booknova.Application.Bookings.Commands.UpdateBookingStatus;
using Booknova.Application.Clients.Commands.AddClientNote;
using Booknova.Application.Bookings.Queries.GetAvailableSlots;
using Booknova.Application.Bookings.Queries.GetBookings;
using Booknova.Infrastructure.Persistence;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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
            [FromQuery] int? page,
            [FromQuery] int? pageSize,
            ISender sender) =>
        {
            var result = await sender.Send(new GetBookingsQuery(salonId, date, page ?? 1, pageSize ?? 25));
            return result.ToHttpResult();
        })
        .WithName("GetBookings");

        group.MapGet("/available-slots", async (
            [FromQuery] Guid employeeId,
            [FromQuery] Guid? serviceId,
            [FromQuery] Guid[]? serviceIds,
            [FromQuery] Guid? locationId,
            [FromQuery] DateOnly date,
            ISender sender) =>
        {
            var result = await sender.Send(new GetAvailableSlotsQuery(employeeId, serviceId, serviceIds?.ToList(), locationId, date));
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

        group.MapPost("/{id:guid}/complete-with-note", async (
            Guid id,
            CompleteBookingWithNoteRequest request,
            ISender sender,
            AppDbContext db) =>
        {
            var bookingRef = await db.Bookings.AsNoTracking()
                .Where(b => b.Id == id)
                .Select(b => new { b.ClientId, b.Status })
                .FirstOrDefaultAsync();
            if (bookingRef is null)
                return Results.NotFound();

            var completeResult = await sender.Send(new UpdateBookingStatusCommand(id, "Completed"));
            if (!completeResult.IsSuccess)
                return completeResult.ToHttpResult();

            if (!string.IsNullOrWhiteSpace(request.StylistNote))
            {
                var note = $"Stylist note ({DateTime.UtcNow:yyyy-MM-dd}): {request.StylistNote.Trim()}";
                await sender.Send(new AddClientNoteCommand(bookingRef.ClientId, note));
            }

            return Results.NoContent();
        })
        .WithName("CompleteBookingWithNote");

        group.MapPost("/{id:guid}/start", async (Guid id, ISender sender) =>
        {
            var result = await sender.Send(new StartBookingCommand(id));
            return result.ToHttpResult();
        })
        .WithName("StartBooking");

        group.MapPost("/{id:guid}/mark-paid", async (Guid id, ISender sender, AppDbContext db) =>
        {
            var booking = await db.Bookings.FindAsync([id], cancellationToken: default);
            if (booking is null) return Results.NotFound();

            try { booking.MarkAdvancePaid(); }
            catch (InvalidOperationException ex) { return Results.BadRequest(ex.Message); }

            await db.SaveChangesAsync();
            return Results.NoContent();
        })
        .WithName("MarkAdvancePaid");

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

        return app;
    }

    public sealed record UpdateBookingStatusRequest(string Status);
    public sealed record CompleteBookingWithNoteRequest(string? StylistNote);
    public sealed record RescheduleBookingRequest(Guid EmployeeId, DateTime StartsAt, DateTime EndsAt);
}
