using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Bookings.Commands.StartBooking;

public sealed record StartBookingCommand(Guid BookingId) : IRequest<Result>;
