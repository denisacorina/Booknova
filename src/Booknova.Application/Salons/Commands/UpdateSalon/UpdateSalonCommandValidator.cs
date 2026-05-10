using FluentValidation;

namespace Booknova.Application.Salons.Commands.UpdateSalon;

public sealed class UpdateSalonCommandValidator : AbstractValidator<UpdateSalonCommand>
{
    public UpdateSalonCommandValidator()
    {
        RuleFor(x => x.SalonId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Website).MaximumLength(500).When(x => !string.IsNullOrWhiteSpace(x.Website));
        RuleFor(x => x.ContactEmail).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.ContactEmail));
        RuleFor(x => x.Phone).MaximumLength(30).When(x => !string.IsNullOrWhiteSpace(x.Phone));
    }
}
