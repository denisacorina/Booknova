using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Salons;
using MediatR;

namespace Booknova.Application.Salons.Commands.CreateSalon;

public sealed class CreateSalonCommandHandler(
    ISalonRepository salonRepository,
    ICurrentTenantService currentTenant,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateSalonCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateSalonCommand request, CancellationToken ct)
    {
        var tenantId = currentTenant.GetTenantIdOrThrow();
        var salon = new Salon(tenantId, request.Name);
        await salonRepository.AddAsync(salon, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success(salon.Id);
    }
}
