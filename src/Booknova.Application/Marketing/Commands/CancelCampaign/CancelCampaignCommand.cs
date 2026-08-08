using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Marketing.Commands.CancelCampaign;

public record CancelCampaignCommand(Guid CampaignId) : IRequest<Result>;
