using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Clients.Queries.GetClientExport;

public sealed class GetClientExportQueryHandler(IClientRepository clientRepo)
    : IRequestHandler<GetClientExportQuery, Result<ClientExportDto>>
{
    public async Task<Result<ClientExportDto>> Handle(GetClientExportQuery request, CancellationToken ct)
    {
        var client = await clientRepo.GetByIdAsync(request.ClientId, ct);
        if (client is null)
            return Result.NotFound("Client not found");

        return Result.Success(new ClientExportDto(
            client.Id,
            client.FullName,
            client.Email?.Value,
            client.Phone?.Value,
            client.VipLevel.ToString(),
            client.NoShowCount,
            client.CreatedAt));
    }
}
