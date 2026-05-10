using FluentValidation;

namespace Booknova.Application.Employees.Commands.UpdateEmployeeSchedule;

public sealed class UpdateEmployeeScheduleCommandValidator : AbstractValidator<UpdateEmployeeScheduleCommand>
{
    public UpdateEmployeeScheduleCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.Schedule).NotNull();

        RuleForEach(x => x.Schedule).ChildRules(item =>
        {
            item.RuleFor(x => x.Day)
                .NotEmpty()
                .Must(day => Enum.TryParse<DayOfWeek>(day, ignoreCase: true, out _))
                .WithMessage("Schedule day is invalid.");

            item.RuleFor(x => x.StartsAt)
                .Must(BeValidTime)
                .When(x => !x.IsOff)
                .WithMessage("Schedule start time is invalid.");

            item.RuleFor(x => x.EndsAt)
                .Must(BeValidTime)
                .When(x => !x.IsOff)
                .WithMessage("Schedule end time is invalid.");

            item.RuleFor(x => x)
                .Must(HaveValidRange)
                .When(x => !x.IsOff)
                .WithMessage("Schedule end time must be after start time.");
        });
    }

    private static bool BeValidTime(string value) => TimeOnly.TryParse(value, out _);

    private static bool HaveValidRange(EmployeeScheduleInput item) =>
        TimeOnly.TryParse(item.StartsAt, out var startsAt)
        && TimeOnly.TryParse(item.EndsAt, out var endsAt)
        && endsAt > startsAt;
}
