using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Clients.Commands.CreateClient;

public sealed record CreateClientCommand(
    string FirstName,
    string LastName,
    string? Email,
    string? Phone) : IRequest<Result<ClientDto>>;

public sealed record ClientDto(Guid Id, string FullName, string? Email, string? Phone);
