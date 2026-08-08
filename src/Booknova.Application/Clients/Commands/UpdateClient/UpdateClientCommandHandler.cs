using Ardalis.Result;
using Booknova.Application.Clients.Queries.GetClients;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Clients.Enums;
using MediatR;

namespace Booknova.Application.Clients.Commands.UpdateClient;

public sealed class UpdateClientCommandHandler(
    IClientRepository clientRepository,
    ICurrentTenantService tenantService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateClientCommand, Result<ClientListDto>>
{
    public async Task<Result<ClientListDto>> Handle(UpdateClientCommand request, CancellationToken ct)
    {
        var tenantId = tenantService.GetTenantIdOrThrow();
        var client = await clientRepository.GetByIdAsync(request.ClientId, ct);
        if (client is null || client.TenantId != tenantId)
            return Result.NotFound("Client not found");

        if (request.VipLevel is not null)
        {
            if (!Enum.TryParse<VipLevel>(request.VipLevel, ignoreCase: true, out var level))
                return Result.Invalid(new ValidationError($"Invalid VIP level: {request.VipLevel}"));
            client.SetVipLevel(level);
        }

        if (request.Blacklist.HasValue)
        {
            if (request.Blacklist.Value)
                client.Blacklist(request.BlacklistReason ?? "Blocked by manager");
            else
                client.RemoveFromBlacklist();
        }

        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(new ClientListDto(
            client.Id,
            client.FullName,
            client.Email?.Value,
            client.Phone?.Value,
            client.VipLevel.ToString(),
            client.NoShowCount,
            client.IsBlacklisted));
    }
}
