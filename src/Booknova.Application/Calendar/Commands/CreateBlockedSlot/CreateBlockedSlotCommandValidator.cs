using FluentValidation;

namespace Booknova.Application.Calendar.Commands.CreateBlockedSlot;

public sealed class CreateBlockedSlotCommandValidator : AbstractValidator<CreateBlockedSlotCommand>
{
    public CreateBlockedSlotCommandValidator()
    {
        RuleFor(x => x.SalonId).NotEmpty();
        RuleFor(x => x.StartsAt).NotEmpty();
        RuleFor(x => x.EndsAt)
            .NotEmpty()
            .GreaterThan(x => x.StartsAt)
            .WithMessage("End time must be after start time.");
        RuleFor(x => x.Reason)
            .MaximumLength(500)
            .When(x => x.Reason is not null);
    }
}
