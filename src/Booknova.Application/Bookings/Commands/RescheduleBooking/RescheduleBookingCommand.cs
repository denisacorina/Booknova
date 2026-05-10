using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Bookings.Commands.RescheduleBooking;

public sealed record RescheduleBookingCommand(
    Guid BookingId,
    Guid EmployeeId,
    DateTime StartsAt,
    DateTime EndsAt) : IRequest<Result>;
