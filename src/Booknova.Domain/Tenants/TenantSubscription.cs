using Booknova.Domain.Tenants.Enums;
using Booknova.SharedKernel;

namespace Booknova.Domain.Tenants;

public class TenantSubscription : BaseEntity
{
    public Guid TenantId { get; private set; }
    public SubscriptionPlan Plan { get; private set; }
    public DateTime StartsAt { get; private set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; private set; }
    public bool IsActive => DateTime.UtcNow <= ExpiresAt;

    protected TenantSubscription() { }

    internal TenantSubscription(Guid tenantId, SubscriptionPlan plan, DateTime expiresAt)
    {
        TenantId = tenantId;
        Plan = plan;
        ExpiresAt = expiresAt;
    }

    public void Extend(DateTime newExpiry) => ExpiresAt = newExpiry;
}
