using Booknova.Domain.Services;

namespace Booknova.Application.Common.Interfaces;

public interface IServiceCategoryRepository : IRepository<ServiceCategory>
{
    Task<ServiceCategory?> GetBySalonAndNameAsync(Guid salonId, string name, CancellationToken ct = default);
    Task<IReadOnlyDictionary<Guid, ServiceCategory>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken ct = default);
}
