using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Bookings.Commands.UpdateBookingStatus;

public sealed record UpdateBookingStatusCommand(Guid BookingId, string Status) : IRequest<Result>;
