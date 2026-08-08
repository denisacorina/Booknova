using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Application.Import.Commands.CreateImportSession;
using MediatR;

namespace Booknova.Application.Import.Queries.GetImportSession;

public sealed class GetImportSessionQueryHandler(
    IImportSessionRepository sessionRepo,
    ICurrentTenantService tenantService)
    : IRequestHandler<GetImportSessionQuery, Result<ImportSessionDto>>
{
    public async Task<Result<ImportSessionDto>> Handle(
        GetImportSessionQuery request, CancellationToken ct)
    {
        var tenantId = tenantService.GetTenantIdOrThrow();
        var session  = await sessionRepo.GetByTenantAsync(request.SessionId, tenantId, ct);

        if (session is null)
            return Result.NotFound("Import session not found");

        return Result.Success(CreateImportSessionCommandHandler.ToDto(session));
    }
}
