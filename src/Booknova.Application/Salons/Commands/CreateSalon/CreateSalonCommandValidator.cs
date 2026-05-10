using FluentValidation;

namespace Booknova.Application.Salons.Commands.CreateSalon;

public sealed class CreateSalonCommandValidator : AbstractValidator<CreateSalonCommand>
{
    public CreateSalonCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
    }
}
