using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Marketing;
using Booknova.Domain.Marketing.Enums;
using MediatR;

namespace Booknova.Application.Marketing.Commands.CreateCampaign;

public sealed class CreateCampaignCommandHandler(
    ICampaignRepository campaignRepository,
    ICurrentTenantService currentTenant,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateCampaignCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateCampaignCommand request, CancellationToken ct)
    {
        var tenantId = currentTenant.GetTenantIdOrThrow();

        if (!Enum.TryParse<CampaignType>(request.Type, ignoreCase: true, out var campaignType))
            return Result.Invalid(new ValidationError("Invalid campaign type."));

        if (!Enum.TryParse<CampaignSegment>(request.TargetSegment, ignoreCase: true, out var targetSegment))
            return Result.Invalid(new ValidationError("Invalid target segment."));

        var campaign = new Campaign(
            tenantId,
            request.Name,
            campaignType,
            targetSegment,
            request.Body,
            request.SubjectLine,
            request.ScheduledAt);

        await campaignRepository.AddAsync(campaign, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(campaign.Id);
    }
}
