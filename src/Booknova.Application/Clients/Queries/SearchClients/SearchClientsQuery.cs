using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Clients.Queries.SearchClients;

public sealed record SearchClientsQuery(string Query) : IRequest<Result<IList<ClientDto>>>;

public sealed record ClientDto(Guid Id, string FullName, string? Email, string? Phone);
