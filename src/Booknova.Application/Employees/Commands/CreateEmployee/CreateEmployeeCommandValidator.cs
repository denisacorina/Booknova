using FluentValidation;
using Booknova.Application.Employees;

namespace Booknova.Application.Employees.Commands.CreateEmployee;

public sealed class CreateEmployeeCommandValidator : AbstractValidator<CreateEmployeeCommand>
{
    public CreateEmployeeCommandValidator()
    {
        RuleFor(x => x.SalonId).NotEmpty();
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100).Must(name => name.Trim().Length > 0);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100).Must(name => name.Trim().Length > 0);
        RuleFor(x => x.Phone).MaximumLength(20);
        RuleFor(x => x.Specialty)
            .NotEmpty()
            .Must(specialty => EmployeeValidationRules.AllowedSpecialties.Contains(specialty, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Specialty must be one of the preset options.");
        RuleFor(x => x.EmployeeType)
            .NotEmpty()
            .Must(type => type.Equals("Employed", StringComparison.OrdinalIgnoreCase) ||
                          type.Equals("RoomRenter", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Employee type must be Employed or RoomRenter.");
        RuleFor(x => x.InviteEmail)
            .EmailAddress()
            .When(x => x.SendInviteEmail && !string.IsNullOrWhiteSpace(x.InviteEmail));
        RuleFor(x => x.InviteEmail)
            .NotEmpty()
            .When(x => x.SendInviteEmail)
            .WithMessage("Invite email is required when invite sending is enabled.");
    }
}
