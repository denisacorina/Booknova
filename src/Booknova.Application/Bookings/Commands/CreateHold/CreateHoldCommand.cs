using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Bookings.Commands.CreateHold;

public sealed record CreateHoldCommand(
    Guid EmployeeId,
    Guid ServiceId,
    DateTime StartsAt,
    DateTime EndsAt,
    string SessionKey) : IRequest<Result<Guid>>;
