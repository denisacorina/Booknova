using FluentValidation;

namespace Booknova.Application.Clients.Commands.AddClientNote;

public sealed class AddClientNoteCommandValidator : AbstractValidator<AddClientNoteCommand>
{
    public AddClientNoteCommandValidator()
    {
        RuleFor(x => x.ClientId).NotEmpty();
        RuleFor(x => x.Content).NotEmpty().MaximumLength(1000);
    }
}

