using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Bookings.Commands.ReleaseHold;

public sealed record ReleaseHoldCommand(string SessionKey) : IRequest<Result>;
