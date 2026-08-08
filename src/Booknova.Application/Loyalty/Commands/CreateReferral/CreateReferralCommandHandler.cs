using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Loyalty;
using MediatR;

namespace Booknova.Application.Loyalty.Commands.CreateReferral;

public sealed class CreateReferralCommandHandler(
    ILoyaltyRepository loyaltyRepository,
    ICurrentTenantService currentTenant,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateReferralCommand, Result<ReferralCreatedDto>>
{
    public async Task<Result<ReferralCreatedDto>> Handle(CreateReferralCommand request, CancellationToken ct)
    {
        var tenantId = currentTenant.GetTenantIdOrThrow();

        var duplicate = await loyaltyRepository.GetReferralByReferrerAndReferredAsync(
            request.ReferrerClientId, request.ReferredClientId, ct);
        if (duplicate is not null)
            return Result.Conflict("This referral already exists.");

        var referral = new ReferralRecord(tenantId, request.ReferrerClientId, request.ReferredClientId, request.RewardPoints);
        await loyaltyRepository.AddReferralAsync(referral, ct);

        // Award points to referrer wallet if one exists
        var referrerWallet = await loyaltyRepository.GetWalletByClientIdAsync(request.ReferrerClientId, ct);
        referrerWallet?.AddPoints(request.RewardPoints, "Referral reward");

        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success(new ReferralCreatedDto(referral.Id));
    }
}
