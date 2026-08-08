using FluentValidation;

namespace Booknova.Application.Loyalty.Commands.RedeemLoyaltyPoints;

public sealed class RedeemLoyaltyPointsCommandValidator : AbstractValidator<RedeemLoyaltyPointsCommand>
{
    public RedeemLoyaltyPointsCommandValidator()
    {
        RuleFor(x => x.WalletId).NotEmpty();
        RuleFor(x => x.Cost).GreaterThan(0).WithMessage("Redemption cost must be greater than zero.");
        RuleFor(x => x.RewardTitle).NotEmpty().MaximumLength(200);
    }
}
