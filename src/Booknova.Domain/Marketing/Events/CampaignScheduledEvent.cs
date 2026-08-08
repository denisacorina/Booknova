using Booknova.SharedKernel;

namespace Booknova.Domain.Marketing.Events;

public record CampaignScheduledEvent(Guid CampaignId, Guid TenantId, DateTime ScheduledAt) : DomainEvent;
