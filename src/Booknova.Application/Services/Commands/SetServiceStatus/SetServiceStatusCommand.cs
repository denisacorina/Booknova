using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Services.Commands.SetServiceStatus;

public sealed record SetServiceStatusCommand(Guid ServiceId, bool IsActive) : IRequest<Result>;
