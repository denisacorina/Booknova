using FluentValidation;

namespace Booknova.Application.Employees.Commands.SetEmployeeStatus;

public sealed class SetEmployeeStatusCommandValidator : AbstractValidator<SetEmployeeStatusCommand>
{
    public SetEmployeeStatusCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
    }
}

