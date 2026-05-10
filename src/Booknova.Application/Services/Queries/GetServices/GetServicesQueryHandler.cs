using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Services.Queries.GetServices;

public sealed class GetServicesQueryHandler(
    IServiceRepository serviceRepository,
    IServiceCategoryRepository categoryRepository)
    : IRequestHandler<GetServicesQuery, Result<IList<ServiceDto>>>
{
    public async Task<Result<IList<ServiceDto>>> Handle(GetServicesQuery request, CancellationToken ct)
    {
        var services = await serviceRepository.GetBySalonAsync(request.SalonId, ct);
        var categories = await categoryRepository.GetByIdsAsync(services.Select(service => service.CategoryId), ct);

        var items = services
            .Select(service => new ServiceDto(
                service.Id,
                service.Name,
                categories.TryGetValue(service.CategoryId, out var category) ? category.Name : "Service",
                service.TotalDuration.Minutes,
                service.Price.Amount,
                service.IsActive))
            .ToList();

        return Result.Success<IList<ServiceDto>>(items);
    }
}
