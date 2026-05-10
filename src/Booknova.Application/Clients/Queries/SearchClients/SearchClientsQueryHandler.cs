using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Clients.Queries.SearchClients;

public sealed class SearchClientsQueryHandler(IClientRepository clientRepository)
    : IRequestHandler<SearchClientsQuery, Result<IList<ClientDto>>>
{
    public async Task<Result<IList<ClientDto>>> Handle(SearchClientsQuery request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Query))
            return Result.Success<IList<ClientDto>>([]);

        var clients = await clientRepository.SearchAsync(request.Query.Trim(), ct);
        var items = clients
            .OrderBy(client => client.FullName)
            .Select(client => new ClientDto(
                client.Id,
                client.FullName,
                client.Email?.Value,
                client.Phone?.Value))
            .ToList();

        return Result.Success<IList<ClientDto>>(items);
    }
}
