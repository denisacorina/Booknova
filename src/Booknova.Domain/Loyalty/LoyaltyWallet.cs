using Booknova.Domain.Loyalty.Events;
using Booknova.SharedKernel;

namespace Booknova.Domain.Loyalty;

public class LoyaltyWallet : TenantAggregateRoot
{
    public Guid ClientId { get; private set; }
    public int Points { get; private set; }
    public decimal CashbackBalance { get; private set; }
    public string ReferralCode { get; private set; } = string.Empty;

    protected LoyaltyWallet() { }

    public LoyaltyWallet(Guid tenantId, Guid clientId, string referralCode) : base(tenantId)
    {
        ClientId = clientId;
        ReferralCode = referralCode;
    }

    public void AddPoints(int points, string reason = "Manual adjustment")
    {
        var earned = Math.Max(0, points);
        Points += earned;
        SetUpdatedAt();
        if (earned > 0)
            AddDomainEvent(new PointsEarnedEvent(Id, ClientId, earned, reason));
    }

    public void Redeem(int cost, string rewardTitle)
    {
        if (Points < cost)
            throw new InvalidOperationException($"Insufficient points: have {Points}, need {cost}.");

        Points -= cost;
        SetUpdatedAt();
        AddDomainEvent(new RewardRedeemedEvent(Id, ClientId, rewardTitle, cost));
        AddDomainEvent(new PointsRedeemedEvent(Id, ClientId, rewardTitle, cost));
    }
}
