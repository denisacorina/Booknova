using System.Text.Json;
using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Import;
using MediatR;

namespace Booknova.Application.Import.Commands.RollbackImport;

public sealed class RollbackImportCommandHandler(
    IImportSessionRepository sessionRepo,
    IClientRepository clientRepo,
    ICurrentTenantService tenantService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<RollbackImportCommand, Result>
{
    public async Task<Result> Handle(RollbackImportCommand request, CancellationToken ct)
    {
        var tenantId = tenantService.GetTenantIdOrThrow();
        var session  = await sessionRepo.GetByTenantAsync(request.SessionId, tenantId, ct);

        if (session is null)
            return Result.NotFound("Import session not found");

        if (session.Status != ImportSessionStatus.Imported)
            return Result.Conflict($"Session cannot be rolled back in status '{session.Status}'");

        var clientIds = JsonSerializer.Deserialize<List<Guid>>(session.ImportedClientIdsJson) ?? [];

        foreach (var clientId in clientIds)
        {
            var client = await clientRepo.GetByIdAsync(clientId, ct);
            if (client is not null)
                clientRepo.Delete(client);
        }

        session.MarkRolledBack();
        sessionRepo.Update(session);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
