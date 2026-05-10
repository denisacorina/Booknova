using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Clients.Queries.GetClients;

public sealed record GetClientsQuery : IRequest<Result<IList<ClientListDto>>>;

public sealed record ClientListDto(
    Guid Id,
    string FullName,
    string? Email,
    string? Phone,
    string VipLevel,
    int NoShowCount,
    bool IsBlacklisted);
