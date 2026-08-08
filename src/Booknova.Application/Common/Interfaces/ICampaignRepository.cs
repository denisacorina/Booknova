using Booknova.Domain.Marketing;

namespace Booknova.Application.Common.Interfaces;

public interface ICampaignRepository
{
    Task<Campaign?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Campaign>> GetByTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task AddAsync(Campaign campaign, CancellationToken ct = default);
}
