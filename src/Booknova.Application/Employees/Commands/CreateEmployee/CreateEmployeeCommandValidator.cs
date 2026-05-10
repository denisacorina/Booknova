using FluentValidation;

namespace Booknova.Application.Employees.Commands.CreateEmployee;

public sealed class CreateEmployeeCommandValidator : AbstractValidator<CreateEmployeeCommand>
{
    private static readonly string[] AllowedSpecialties =
    [
        "Hair Stylist",
        "Nail Technician",
        "Beard Artist",
        "Spa & Massage",
        "Skin Care",
        "General Staff"
    ];

    public CreateEmployeeCommandValidator()
    {
        RuleFor(x => x.SalonId).NotEmpty();
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Phone).MaximumLength(20);
        RuleFor(x => x.Specialty)
            .NotEmpty()
            .Must(specialty => AllowedSpecialties.Contains(specialty, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Specialty must be one of the preset options.");
    }
}
