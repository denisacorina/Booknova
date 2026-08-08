using Booknova.SharedKernel;

namespace Booknova.Domain.Loyalty.Events;

public sealed record ReferralCreatedEvent(
    Guid ReferralRecordId,
    Guid ReferrerClientId,
    Guid ReferredClientId,
    int RewardPoints) : DomainEvent;
