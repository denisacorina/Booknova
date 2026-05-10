using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Bookings.Commands.CreateBooking;

public sealed record CreateBookingCommand(
    Guid SalonId,
    Guid LocationId,
    Guid EmployeeId,
    Guid ClientId,
    Guid? ServiceId,
    IList<Guid>? ServiceIds,
    DateTime StartsAt,
    string? Notes) : IRequest<Result<Guid>>;
