using Ardalis.Result;
using Booknova.Application.Clients.Queries.GetClients;
using MediatR;

namespace Booknova.Application.Clients.Commands.UpdateClient;

public sealed record UpdateClientCommand(
    Guid ClientId,
    string? VipLevel = null,
    bool? Blacklist = null,
    string? BlacklistReason = null)
    : IRequest<Result<ClientListDto>>;
