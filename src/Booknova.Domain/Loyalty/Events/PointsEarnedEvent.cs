using Booknova.SharedKernel;

namespace Booknova.Domain.Loyalty.Events;

public sealed record PointsEarnedEvent(
    Guid WalletId,
    Guid ClientId,
    int Points,
    string Reason) : DomainEvent;
