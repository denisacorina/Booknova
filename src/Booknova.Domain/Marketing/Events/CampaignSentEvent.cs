using Booknova.SharedKernel;

namespace Booknova.Domain.Marketing.Events;

public record CampaignSentEvent(Guid CampaignId, Guid TenantId, int TotalRecipients, int TotalSent) : DomainEvent;
