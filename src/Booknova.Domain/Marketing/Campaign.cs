using Booknova.Domain.Marketing.Enums;
using Booknova.Domain.Marketing.Events;
using Booknova.SharedKernel;

namespace Booknova.Domain.Marketing;

public class Campaign : TenantAggregateRoot
{
    public string Name { get; private set; } = null!;
    public CampaignType Type { get; private set; }
    public CampaignSegment TargetSegment { get; private set; }
    public CampaignStatus Status { get; private set; } = CampaignStatus.Draft;
    public DateTime? ScheduledAt { get; private set; }
    public DateTime? SentAt { get; private set; }
    public string? SubjectLine { get; private set; }
    public string Body { get; private set; } = null!;
    public int TotalRecipients { get; private set; }
    public int TotalSent { get; private set; }

    protected Campaign() { }

    public Campaign(
        Guid tenantId,
        string name,
        CampaignType type,
        CampaignSegment targetSegment,
        string body,
        string? subjectLine = null,
        DateTime? scheduledAt = null)
        : base(tenantId)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Campaign name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(body)) throw new ArgumentException("Campaign body is required.", nameof(body));

        Name = name;
        Type = type;
        TargetSegment = targetSegment;
        Body = body;
        SubjectLine = subjectLine;

        if (scheduledAt.HasValue)
        {
            Schedule(scheduledAt.Value);
        }
    }

    public void Schedule(DateTime at)
    {
        if (Status is CampaignStatus.Sent or CampaignStatus.Cancelled)
            throw new InvalidOperationException($"Cannot schedule a campaign with status {Status}.");

        ScheduledAt = at;
        Status = CampaignStatus.Scheduled;
        SetUpdatedAt();
        AddDomainEvent(new CampaignScheduledEvent(Id, TenantId, at));
    }

    public void MarkSent(int recipients, int sent)
    {
        if (Status is CampaignStatus.Cancelled)
            throw new InvalidOperationException("Cannot mark a cancelled campaign as sent.");

        TotalRecipients = recipients;
        TotalSent = sent;
        SentAt = DateTime.UtcNow;
        Status = CampaignStatus.Sent;
        SetUpdatedAt();
        AddDomainEvent(new CampaignSentEvent(Id, TenantId, recipients, sent));
    }

    public void Cancel()
    {
        if (Status is CampaignStatus.Sent)
            throw new InvalidOperationException("Cannot cancel a campaign that has already been sent.");
        if (Status is CampaignStatus.Cancelled)
            throw new InvalidOperationException("Campaign is already cancelled.");

        Status = CampaignStatus.Cancelled;
        SetUpdatedAt();
    }
}
