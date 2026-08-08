using Ardalis.Result;
using Booknova.Application.Marketing.Queries.GetCampaigns;
using MediatR;

namespace Booknova.Application.Marketing.Queries.GetCampaigns;

public record GetCampaignsQuery : IRequest<Result<IReadOnlyList<CampaignDto>>>;
