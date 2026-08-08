using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Bookings.Commands.CreateBooking;

public sealed record CreateBookingCommand(
    Guid SalonId,
    Guid LocationId,
    Guid? EmployeeId,
    Guid ClientId,
    Guid? ServiceId,
    IList<Guid>? ServiceIds,
    DateTime StartsAt,
    string? Notes,
    Guid? OfferId = null,
    Guid? ClientPackageId = null,
    string? Source = null) : IRequest<Result<Guid>>;
