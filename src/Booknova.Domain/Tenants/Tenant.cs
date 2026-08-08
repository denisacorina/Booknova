using Booknova.Domain.Tenants.Enums;
using Booknova.Domain.Tenants.Events;
using Booknova.SharedKernel;

namespace Booknova.Domain.Tenants;

public class Tenant : AggregateRoot
{
    public string Name { get; private set; } = string.Empty;
    public string Slug { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;
    public DateTime? SuspendedAt { get; private set; }
    public string? StripeCustomerId { get; private set; }

    private readonly List<TenantSubscription> _subscriptions = [];
    public IReadOnlyList<TenantSubscription> Subscriptions => _subscriptions.AsReadOnly();

    public SubscriptionPlan CurrentPlan =>
        _subscriptions.Where(s => s.IsActive).OrderByDescending(s => s.Plan).FirstOrDefault()?.Plan
        ?? SubscriptionPlan.Free;

    protected Tenant() { }

    public Tenant(string name, string slug)
    {
        Name = name;
        Slug = slug.ToLowerInvariant().Trim();
        AddDomainEvent(new TenantCreated(Id, name, Slug));
    }

    public void SetStripeCustomer(string stripeCustomerId)
    {
        StripeCustomerId = stripeCustomerId;
        SetUpdatedAt();
    }

    public void Suspend(string reason)
    {
        IsActive = false;
        SuspendedAt = DateTime.UtcNow;
        SetUpdatedAt();
        AddDomainEvent(new TenantSuspended(Id, reason));
    }

    public void Activate()
    {
        IsActive = true;
        SuspendedAt = null;
        SetUpdatedAt();
    }

    public TenantSubscription Subscribe(SubscriptionPlan plan, DateTime expiresAt)
    {
        var subscription = new TenantSubscription(Id, plan, expiresAt);
        _subscriptions.Add(subscription);
        SetUpdatedAt();
        return subscription;
    }

    public TenantSubscription SubscribeStripe(
        SubscriptionPlan plan,
        DateTime currentPeriodEnd,
        string stripeSubscriptionId,
        string stripePriceId,
        string stripeStatus)
    {
        var subscription = new TenantSubscription(Id, plan, currentPeriodEnd, stripeSubscriptionId, stripePriceId, stripeStatus);
        _subscriptions.Add(subscription);
        SetUpdatedAt();
        return subscription;
    }
}
