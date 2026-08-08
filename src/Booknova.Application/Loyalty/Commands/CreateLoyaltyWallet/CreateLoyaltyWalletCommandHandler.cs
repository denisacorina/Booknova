using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Loyalty;
using MediatR;

namespace Booknova.Application.Loyalty.Commands.CreateLoyaltyWallet;

public sealed class CreateLoyaltyWalletCommandHandler(
    ILoyaltyRepository loyaltyRepository,
    ICurrentTenantService currentTenant,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateLoyaltyWalletCommand, Result<LoyaltyWalletCreatedDto>>
{
    private const int ReferralRewardPoints = 50;

    public async Task<Result<LoyaltyWalletCreatedDto>> Handle(CreateLoyaltyWalletCommand request, CancellationToken ct)
    {
        var tenantId = currentTenant.GetTenantIdOrThrow();

        if (await loyaltyRepository.WalletExistsForClientAsync(request.ClientId, ct))
            return Result.Conflict("Client already has a loyalty wallet.");

        var referralCode = string.IsNullOrWhiteSpace(request.ReferralCode)
            ? Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()
            : request.ReferralCode.Trim().ToUpperInvariant();

        var wallet = new LoyaltyWallet(tenantId, request.ClientId, referralCode);
        await loyaltyRepository.AddWalletAsync(wallet, ct);

        // Award the referrer when a valid referral code is used
        if (!string.IsNullOrWhiteSpace(request.UsedReferralCode))
        {
            var referrerWallet = await loyaltyRepository.GetWalletByReferralCodeAsync(
                request.UsedReferralCode.Trim().ToUpperInvariant(), ct);

            if (referrerWallet is not null && referrerWallet.ClientId != request.ClientId)
            {
                referrerWallet.AddPoints(ReferralRewardPoints, "Referral reward");
                var referral = new ReferralRecord(tenantId, referrerWallet.ClientId, request.ClientId, ReferralRewardPoints);
                await loyaltyRepository.AddReferralAsync(referral, ct);
            }
        }

        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success(new LoyaltyWalletCreatedDto(wallet.Id, wallet.ReferralCode));
    }
}
