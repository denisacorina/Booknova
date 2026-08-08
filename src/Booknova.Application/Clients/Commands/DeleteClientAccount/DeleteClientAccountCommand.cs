using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Clients.Commands.DeleteClientAccount;

public sealed record DeleteClientAccountCommand(Guid ClientId) : IRequest<Result>;
