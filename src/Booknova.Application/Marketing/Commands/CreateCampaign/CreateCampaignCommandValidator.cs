using FluentValidation;

namespace Booknova.Application.Marketing.Commands.CreateCampaign;

public class CreateCampaignCommandValidator : AbstractValidator<CreateCampaignCommand>
{
    public CreateCampaignCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Campaign name is required.")
            .MaximumLength(200).WithMessage("Campaign name must not exceed 200 characters.");

        RuleFor(x => x.Body)
            .NotEmpty().WithMessage("Campaign body is required.");

        RuleFor(x => x.Type)
            .NotEmpty().WithMessage("Campaign type is required.")
            .Must(t => Enum.TryParse<Domain.Marketing.Enums.CampaignType>(t, out _))
            .WithMessage("Invalid campaign type. Must be 'Email' or 'SMS'.");

        RuleFor(x => x.TargetSegment)
            .NotEmpty().WithMessage("Target segment is required.")
            .Must(s => Enum.TryParse<Domain.Marketing.Enums.CampaignSegment>(s, out _))
            .WithMessage("Invalid target segment.");
    }
}
