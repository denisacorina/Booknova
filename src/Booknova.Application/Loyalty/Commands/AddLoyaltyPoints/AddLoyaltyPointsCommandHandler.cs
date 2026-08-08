using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Loyalty.Commands.AddLoyaltyPoints;

public sealed class AddLoyaltyPointsCommandHandler(
    ILoyaltyRepository loyaltyRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<AddLoyaltyPointsCommand, Result<LoyaltyWalletDto>>
{
    public async Task<Result<LoyaltyWalletDto>> Handle(AddLoyaltyPointsCommand request, CancellationToken ct)
    {
        var wallet = await loyaltyRepository.GetWalletByIdAsync(request.WalletId, ct);
        if (wallet is null)
            return Result.NotFound("Loyalty wallet not found.");

        wallet.AddPoints(request.Points, request.Reason);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(new LoyaltyWalletDto(
            wallet.Id,
            wallet.ClientId,
            wallet.Points,
            wallet.CashbackBalance,
            wallet.ReferralCode));
    }
}
