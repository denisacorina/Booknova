using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Clients.Queries.GetClients;

public sealed class GetClientsQueryHandler(
    IClientRepository clientRepository,
    IEmployeeRepository employeeRepository,
    ICurrentUserService currentUser)
    : IRequestHandler<GetClientsQuery, Result<IList<ClientListDto>>>
{
    public async Task<Result<IList<ClientListDto>>> Handle(GetClientsQuery request, CancellationToken ct)
    {
        IList<Domain.Clients.Client> clients;

        if (currentUser.Roles.Contains("Employee") && currentUser.UserId.HasValue)
        {
            var employee = await employeeRepository.GetByUserIdAsync(currentUser.UserId.Value, ct);
            clients = employee is null
                ? new List<Domain.Clients.Client>()
                : await clientRepository.GetByEmployeeBookingsAsync(employee.Id, ct);
        }
        else
        {
            clients = await clientRepository.GetListAsync(ct);
        }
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
