using FluentValidation;

namespace Booknova.Application.Loyalty.Commands.CreateReferral;

public sealed class CreateReferralCommandValidator : AbstractValidator<CreateReferralCommand>
{
    public CreateReferralCommandValidator()
    {
        RuleFor(x => x.ReferrerClientId).NotEmpty();
        RuleFor(x => x.ReferredClientId).NotEmpty();
        RuleFor(x => x.RewardPoints).GreaterThan(0).WithMessage("Reward points must be greater than zero.");
        RuleFor(x => x).Must(x => x.ReferrerClientId != x.ReferredClientId)
            .WithMessage("Referrer and referred client cannot be the same.");
    }
}
