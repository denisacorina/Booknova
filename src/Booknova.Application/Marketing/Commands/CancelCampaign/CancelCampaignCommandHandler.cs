using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Marketing.Commands.CancelCampaign;

public sealed class CancelCampaignCommandHandler(
    ICampaignRepository campaignRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CancelCampaignCommand, Result>
{
    public async Task<Result> Handle(CancelCampaignCommand request, CancellationToken ct)
    {
        var campaign = await campaignRepository.GetByIdAsync(request.CampaignId, ct);
        if (campaign is null)
            return Result.NotFound("Campaign not found.");

        try
        {
            campaign.Cancel();
        }
        catch (InvalidOperationException ex)
        {
            return Result.Conflict(ex.Message);
        }

        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
