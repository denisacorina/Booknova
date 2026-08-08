using Booknova.Application.Employees;
using FluentValidation;

namespace Booknova.Application.Employees.Commands.UpdateEmployee;

public sealed class UpdateEmployeeCommandValidator : AbstractValidator<UpdateEmployeeCommand>
{
    public UpdateEmployeeCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100).Must(name => name.Trim().Length > 0);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100).Must(name => name.Trim().Length > 0);
        RuleFor(x => x.Phone).MaximumLength(20).When(x => !string.IsNullOrWhiteSpace(x.Phone));

        RuleFor(x => x.Specialty)
            .Must(specialty => string.IsNullOrWhiteSpace(specialty) ||
                               EmployeeValidationRules.AllowedSpecialties.Contains(specialty, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Specialty must be one of the preset options.");

        RuleFor(x => x.EmployeeType)
            .Must(type => string.IsNullOrWhiteSpace(type) ||
                          type.Equals("Employed", StringComparison.OrdinalIgnoreCase) ||
                          type.Equals("RoomRenter", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Employee type must be Employed or RoomRenter.");

        RuleFor(x => x.CommissionPercentage)
            .InclusiveBetween(0, 100)
            .When(x => x.CommissionPercentage.HasValue);

        RuleFor(x => x.AdvancePaymentAmount)
            .GreaterThanOrEqualTo(0)
            .When(x => x.AdvancePaymentAmount.HasValue);

        RuleFor(x => x.AdvancePaymentAmount)
            .GreaterThan(0)
            .When(x => x.UseSalonAdvancePaymentPolicy == false && x.RequiresAdvancePayment == true)
            .WithMessage("Advance payment amount must be greater than 0 when advance payment is required.");
    }
}
