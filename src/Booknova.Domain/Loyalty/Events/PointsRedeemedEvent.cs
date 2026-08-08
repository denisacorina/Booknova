using Booknova.SharedKernel;

namespace Booknova.Domain.Loyalty.Events;

public sealed record PointsRedeemedEvent(
    Guid WalletId,
    Guid ClientId,
    string RewardTitle,
    int PointsCost) : DomainEvent;
