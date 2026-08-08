using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Loyalty.Commands.RedeemLoyaltyPoints;

public sealed class RedeemLoyaltyPointsCommandHandler(
    ILoyaltyRepository loyaltyRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<RedeemLoyaltyPointsCommand, Result<RedeemResultDto>>
{
    public async Task<Result<RedeemResultDto>> Handle(RedeemLoyaltyPointsCommand request, CancellationToken ct)
    {
        var wallet = await loyaltyRepository.GetWalletByIdAsync(request.WalletId, ct);
        if (wallet is null)
            return Result.NotFound("Loyalty wallet not found.");

        try
        {
            wallet.Redeem(request.Cost, request.RewardTitle);
        }
        catch (InvalidOperationException ex)
        {
            return Result.Invalid(new Ardalis.Result.ValidationError(ex.Message));
        }

        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(new RedeemResultDto(
            wallet.Id,
            wallet.ClientId,
            wallet.Points,
            wallet.CashbackBalance,
            wallet.ReferralCode));
    }
}
