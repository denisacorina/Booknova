using FluentValidation;

namespace Booknova.Application.Clients.Commands.DeleteClientAccount;

public sealed class DeleteClientAccountCommandValidator : AbstractValidator<DeleteClientAccountCommand>
{
    public DeleteClientAccountCommandValidator()
    {
        RuleFor(x => x.ClientId).NotEmpty();
    }
}

