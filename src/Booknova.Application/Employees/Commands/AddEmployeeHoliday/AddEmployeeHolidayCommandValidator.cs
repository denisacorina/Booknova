using FluentValidation;

namespace Booknova.Application.Employees.Commands.AddEmployeeHoliday;

public sealed class AddEmployeeHolidayCommandValidator : AbstractValidator<AddEmployeeHolidayCommand>
{
    public AddEmployeeHolidayCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.Date)
            .Must(date => date >= DateOnly.FromDateTime(DateTime.UtcNow.Date))
            .WithMessage("Holiday date must be today or in the future.");
        RuleFor(x => x.Note).MaximumLength(500).When(x => x.Note is not null);
    }
}
