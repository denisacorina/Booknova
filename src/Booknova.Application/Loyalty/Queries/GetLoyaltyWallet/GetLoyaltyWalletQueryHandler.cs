using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Loyalty.Queries.GetLoyaltyWallet;

public sealed class GetLoyaltyWalletQueryHandler(
    ILoyaltyRepository loyaltyRepository)
    : IRequestHandler<GetLoyaltyWalletQuery, Result<LoyaltyWalletDetailDto>>
{
    public async Task<Result<LoyaltyWalletDetailDto>> Handle(GetLoyaltyWalletQuery request, CancellationToken ct)
    {
        var wallet = await loyaltyRepository.GetWalletByClientIdAsync(request.ClientId, ct);
        if (wallet is null)
            return Result.NotFound("Loyalty wallet not found for this client.");

        var referrals = await loyaltyRepository.GetReferralsByReferrerClientAsync(request.ClientId, ct);

        var referralDtos = referrals
            .OrderByDescending(r => r.CreatedAt)
            .Take(10)
            .Select(r => new ReferralSummaryDto(r.Id, r.ReferredClientId, r.RewardPoints, r.CreatedAt))
            .ToList();

        return Result.Success(new LoyaltyWalletDetailDto(
            wallet.Id,
            wallet.ClientId,
            wallet.Points,
            wallet.CashbackBalance,
            wallet.ReferralCode,
            referralDtos));
    }
}
