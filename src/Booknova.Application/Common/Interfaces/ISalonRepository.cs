using Booknova.Domain.Salons;

namespace Booknova.Application.Common.Interfaces;

public interface ISalonRepository : IRepository<Salon>
{
    Task<Salon?> GetWithLocationsAsync(Guid salonId, CancellationToken ct = default);
    Task<Salon?> GetBySlugAsync(string slug, CancellationToken ct = default);
    Task<IList<Salon>> GetByTenantAsync(Guid tenantId, CancellationToken ct = default);
}
