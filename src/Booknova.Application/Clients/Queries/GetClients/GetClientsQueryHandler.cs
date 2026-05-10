using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Clients.Queries.GetClients;

public sealed class GetClientsQueryHandler(IClientRepository clientRepository)
    : IRequestHandler<GetClientsQuery, Result<IList<ClientListDto>>>
{
    public async Task<Result<IList<ClientListDto>>> Handle(GetClientsQuery request, CancellationToken ct)
    {
        var clients = await clientRepository.GetListAsync(ct);
        var items = clients
            .Select(client => new ClientListDto(
                client.Id,
                client.FullName,
                client.Email?.Value,
                client.Phone?.Value,
                client.VipLevel.ToString(),
                client.NoShowCount,
                client.IsBlacklisted))
            .ToList();

        return Result.Success<IList<ClientListDto>>(items);
    }
}
