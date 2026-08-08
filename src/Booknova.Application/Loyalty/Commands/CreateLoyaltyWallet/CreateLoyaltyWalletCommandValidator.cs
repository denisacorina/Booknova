using FluentValidation;

namespace Booknova.Application.Loyalty.Commands.CreateLoyaltyWallet;

public sealed class CreateLoyaltyWalletCommandValidator : AbstractValidator<CreateLoyaltyWalletCommand>
{
    public CreateLoyaltyWalletCommandValidator()
    {
        RuleFor(x => x.ClientId).NotEmpty();
        RuleFor(x => x.ReferralCode).NotEmpty().MaximumLength(30);
        RuleFor(x => x.UsedReferralCode).MaximumLength(30)
            .When(x => !string.IsNullOrWhiteSpace(x.UsedReferralCode));
    }
}
