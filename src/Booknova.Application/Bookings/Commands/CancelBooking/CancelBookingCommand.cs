using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Bookings.Commands.CancelBooking;

public sealed record CancelBookingCommand(Guid BookingId, string Reason) : IRequest<Result>;
