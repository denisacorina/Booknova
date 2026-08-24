using Booknova.BookingService.Application;
using Microsoft.AspNetCore.Mvc;

namespace Booknova.BookingService.Endpoints;

public static class BookingEndpoints
{
    public static IEndpointRouteBuilder MapBookingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/bookings")
            .WithTags("Bookings")
            .RequireAuthorization("TenantMember");

        group.MapGet("/", async (
            [FromQuery] Guid salonId,
            [FromQuery] DateOnly date,
            [FromQuery] int? page,
            [FromQuery] int? pageSize,
            BookingQueryService service,
            CancellationToken cancellationToken) =>
            ToResult(await service.GetBookingsAsync(salonId, date, page ?? 1, pageSize ?? 25, cancellationToken)))
            .WithName("GetBookings");

        group.MapGet("/available-slots", async (
            [FromQuery] Guid employeeId,
            [FromQuery] Guid? serviceId,
            [FromQuery] Guid[]? serviceIds,
            [FromQuery] Guid? locationId,
            [FromQuery] DateOnly date,
            BookingQueryService service,
            CancellationToken cancellationToken) =>
            ToResult(await service.GetAvailableSlotsAsync(employeeId, serviceId, serviceIds, locationId, date, cancellationToken)))
            .WithName("GetAvailableSlots");

        group.MapPost("/", async (CreateBookingRequest request, BookingCommandService service, CancellationToken cancellationToken) =>
        {
            var result = await service.CreateAsync(request, cancellationToken);
            return result.IsSuccess
                ? Results.Created($"/api/bookings/{result.Value}", new CreatedBookingResponse(result.Value))
                : ToError(result.Error!.Value, result.Message!);
        }).WithName("CreateBooking");

        group.MapDelete("/{id:guid}", async (Guid id, [FromQuery] string? reason, BookingCommandService service, CancellationToken cancellationToken) =>
            ToResult(await service.CancelAsync(id, reason ?? "Cancelled by user", cancellationToken)))
            .WithName("CancelBooking");

        group.MapPost("/{id:guid}/status", async (Guid id, UpdateBookingStatusRequest request, BookingCommandService service, CancellationToken cancellationToken) =>
            ToResult(await service.UpdateStatusAsync(id, request.Status, cancellationToken)))
            .WithName("UpdateBookingStatus");

        group.MapPost("/{id:guid}/complete-with-note", async (Guid id, CompleteBookingWithNoteRequest request, BookingCommandService service, CancellationToken cancellationToken) =>
            ToResult(await service.CompleteWithNoteAsync(id, request.StylistNote, cancellationToken)))
            .WithName("CompleteBookingWithNote");

        group.MapPost("/{id:guid}/start", async (Guid id, BookingCommandService service, CancellationToken cancellationToken) =>
            ToResult(await service.StartAsync(id, cancellationToken)))
            .WithName("StartBooking");

        group.MapPost("/{id:guid}/mark-paid", async (Guid id, BookingCommandService service, CancellationToken cancellationToken) =>
            ToResult(await service.MarkPaidAsync(id, cancellationToken)))
            .WithName("MarkBookingAdvancePaid");

        group.MapPatch("/{id:guid}/reschedule", async (Guid id, RescheduleBookingRequest request, BookingCommandService service, CancellationToken cancellationToken) =>
            ToResult(await service.RescheduleAsync(id, request, cancellationToken)))
            .WithName("RescheduleBooking");

        return endpoints;
    }

    private static IResult ToResult(OperationResult result) =>
        result.IsSuccess ? Results.NoContent() : ToError(result.Error!.Value, result.Message!);

    private static IResult ToResult<T>(OperationResult<T> result) =>
        result.IsSuccess ? Results.Ok(result.Value) : ToError(result.Error!.Value, result.Message!);

    private static IResult ToError(OperationError error, string message) => error switch
    {
        OperationError.Validation => Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Validation failed", detail: message),
        OperationError.NotFound => Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Not found", detail: message),
        OperationError.Forbidden => Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Forbidden", detail: message),
        OperationError.Conflict => Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict", detail: message),
        _ => Results.Problem(statusCode: StatusCodes.Status422UnprocessableEntity, title: "Booking operation failed", detail: message)
    };
}
