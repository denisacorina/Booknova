using Booknova.Domain.Loyalty.Events;
using Booknova.SharedKernel;

namespace Booknova.Domain.Loyalty;

public class ReferralRecord : TenantAggregateRoot
{
    public Guid ReferrerClientId { get; private set; }
    public Guid ReferredClientId { get; private set; }
    public int RewardPoints { get; private set; }

    protected ReferralRecord() { }

    public ReferralRecord(Guid tenantId, Guid referrerClientId, Guid referredClientId, int rewardPoints) : base(tenantId)
    {
        ReferrerClientId = referrerClientId;
        ReferredClientId = referredClientId;
        RewardPoints = rewardPoints;
        AddDomainEvent(new ReferralCreatedEvent(Id, referrerClientId, referredClientId, rewardPoints));
    }
}
