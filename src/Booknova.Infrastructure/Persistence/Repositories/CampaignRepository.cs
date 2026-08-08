using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Marketing;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Infrastructure.Persistence.Repositories;

public class CampaignRepository(AppDbContext db) : ICampaignRepository
{
    public async Task<Campaign?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await db.Campaigns.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IReadOnlyList<Campaign>> GetByTenantAsync(Guid tenantId, CancellationToken ct = default) =>
        await db.Campaigns
            .Where(c => c.TenantId == tenantId)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync(ct);

    public async Task AddAsync(Campaign campaign, CancellationToken ct = default) =>
        await db.Campaigns.AddAsync(campaign, ct);
}
