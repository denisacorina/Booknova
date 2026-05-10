using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Salons.Commands.CreateSalon;

public sealed record CreateSalonCommand(string Name) : IRequest<Result<Guid>>;
