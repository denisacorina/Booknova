namespace Booknova.Application.Marketing.Queries.GetCampaigns;

public record CampaignDto(
    Guid Id,
    string Name,
    string Type,
    string TargetSegment,
    string Status,
    string? SubjectLine,
    string Body,
    int TotalRecipients,
    int TotalSent,
    DateTime? ScheduledAt,
    DateTime? SentAt,
    DateTime CreatedAt);
