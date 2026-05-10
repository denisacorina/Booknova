using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Salons.Queries.GetSalons;

public sealed class GetSalonsQueryHandler(
    ISalonRepository salonRepository,
    ICurrentTenantService currentTenant)
    : IRequestHandler<GetSalonsQuery, Result<IList<SalonDto>>>
{
    public async Task<Result<IList<SalonDto>>> Handle(GetSalonsQuery request, CancellationToken ct)
    {
        var tenantId = currentTenant.GetTenantIdOrThrow();
        var salons = await salonRepository.GetByTenantAsync(tenantId, ct);

        var items = salons
            .Select(salon =>
            {
                var mainLocationId = salon.Locations.FirstOrDefault(l => l.IsMainLocation)?.Id
                    ?? salon.Locations.FirstOrDefault()?.Id;

                return new SalonDto(salon.Id, salon.Name, mainLocationId);
            })
            .ToList();

        return Result.Success<IList<SalonDto>>(items);
    }
}
