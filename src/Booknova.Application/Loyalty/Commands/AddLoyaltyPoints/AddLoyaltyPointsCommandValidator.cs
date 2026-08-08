using FluentValidation;

namespace Booknova.Application.Loyalty.Commands.AddLoyaltyPoints;

public sealed class AddLoyaltyPointsCommandValidator : AbstractValidator<AddLoyaltyPointsCommand>
{
    public AddLoyaltyPointsCommandValidator()
    {
        RuleFor(x => x.WalletId).NotEmpty();
        RuleFor(x => x.Points).GreaterThan(0).WithMessage("Points must be greater than zero.");
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(200);
    }
}
