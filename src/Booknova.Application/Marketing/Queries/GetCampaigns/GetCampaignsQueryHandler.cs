using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Marketing.Queries.GetCampaigns;

public sealed class GetCampaignsQueryHandler(
    ICampaignRepository campaignRepository,
    ICurrentTenantService currentTenant)
    : IRequestHandler<GetCampaignsQuery, Result<IReadOnlyList<CampaignDto>>>
{
    public async Task<Result<IReadOnlyList<CampaignDto>>> Handle(GetCampaignsQuery request, CancellationToken ct)
    {
        var tenantId = currentTenant.GetTenantIdOrThrow();
        var campaigns = await campaignRepository.GetByTenantAsync(tenantId, ct);

        var dtos = campaigns.Select(c => new CampaignDto(
            c.Id,
            c.Name,
            c.Type.ToString(),
            c.TargetSegment.ToString(),
            c.Status.ToString(),
            c.SubjectLine,
            c.Body,
            c.TotalRecipients,
            c.TotalSent,
            c.ScheduledAt,
            c.SentAt,
            c.CreatedAt))
            .ToList();

        return Result.Success<IReadOnlyList<CampaignDto>>(dtos);
    }
}
