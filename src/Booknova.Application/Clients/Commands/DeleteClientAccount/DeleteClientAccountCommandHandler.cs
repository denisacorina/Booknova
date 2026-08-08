using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Clients.Commands.DeleteClientAccount;

public sealed class DeleteClientAccountCommandHandler(
    IClientRepository clientRepo,
    ICurrentTenantService tenantService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteClientAccountCommand, Result>
{
    public async Task<Result> Handle(DeleteClientAccountCommand request, CancellationToken ct)
    {
        var tenantId = tenantService.GetTenantIdOrThrow();
        var client = await clientRepo.GetByIdAsync(request.ClientId, ct);
        if (client is null || client.TenantId != tenantId)
            return Result.NotFound("Client not found");

        clientRepo.Delete(client);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
