using Booknova.SharedKernel;

namespace Booknova.Domain.Loyalty.Events;

public sealed record RewardRedeemedEvent(
    Guid WalletId,
    Guid ClientId,
    string RewardTitle,
    int PointsCost) : DomainEvent;
