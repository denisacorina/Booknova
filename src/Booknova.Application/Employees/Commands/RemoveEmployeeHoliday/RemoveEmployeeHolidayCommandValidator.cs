using FluentValidation;

namespace Booknova.Application.Employees.Commands.RemoveEmployeeHoliday;

public sealed class RemoveEmployeeHolidayCommandValidator : AbstractValidator<RemoveEmployeeHolidayCommand>
{
    public RemoveEmployeeHolidayCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.HolidayId).NotEmpty();
    }
}

