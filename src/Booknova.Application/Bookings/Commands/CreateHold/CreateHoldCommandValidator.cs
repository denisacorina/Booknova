using FluentValidation;

namespace Booknova.Application.Bookings.Commands.CreateHold;

public sealed class CreateHoldCommandValidator : AbstractValidator<CreateHoldCommand>
{
    public CreateHoldCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.ServiceId).NotEmpty();
        RuleFor(x => x.StartsAt)
            .GreaterThan(DateTime.UtcNow)
            .WithMessage("Hold must be for a future time slot.");
        RuleFor(x => x.EndsAt)
            .GreaterThan(x => x.StartsAt)
            .WithMessage("End time must be after start time.");
        RuleFor(x => x.SessionKey)
            .NotEmpty()
            .MaximumLength(200);
    }
}
