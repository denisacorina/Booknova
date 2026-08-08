using Booknova.Domain.Marketplace;

namespace Booknova.Application.Common.Interfaces;

public interface IEmployeePromotionRepository : IRepository<EmployeeServicePromotion>
{
    Task<IList<EmployeeServicePromotion>> GetByEmployeeAsync(Guid employeeId, CancellationToken ct = default);
}
