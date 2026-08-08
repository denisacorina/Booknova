using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Marketing.Commands.CreateCampaign;

public record CreateCampaignCommand(
    string Name,
    string Type,
    string TargetSegment,
    string? SubjectLine,
    string Body,
    DateTime? ScheduledAt) : IRequest<Result<Guid>>;
