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

    public string? StripeSubscriptionId { get; private set; }
    public string? StripePriceId { get; private set; }
    public string? StripeStatus { get; private set; }

    protected TenantSubscription() { }

    internal TenantSubscription(Guid tenantId, SubscriptionPlan plan, DateTime expiresAt)
    {
        TenantId = tenantId;
        Plan = plan;
        ExpiresAt = expiresAt;
    }

    internal TenantSubscription(
        Guid tenantId,
        SubscriptionPlan plan,
        DateTime expiresAt,
        string stripeSubscriptionId,
        string stripePriceId,
        string stripeStatus)
    {
        TenantId = tenantId;
        Plan = plan;
        ExpiresAt = expiresAt;
        StripeSubscriptionId = stripeSubscriptionId;
        StripePriceId = stripePriceId;
        StripeStatus = stripeStatus;
    }

    public void Extend(DateTime newExpiry) => ExpiresAt = newExpiry;

    public void UpdateStripeStatus(string status, DateTime? newPeriodEnd = null)
    {
        StripeStatus = status;
        if (newPeriodEnd.HasValue)
            ExpiresAt = newPeriodEnd.Value;
    }

    public void Cancel()
    {
        StripeStatus = "canceled";
        ExpiresAt = DateTime.UtcNow;
    }
}
