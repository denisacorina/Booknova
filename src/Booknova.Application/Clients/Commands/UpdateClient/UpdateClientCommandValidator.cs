using FluentValidation;

namespace Booknova.Application.Clients.Commands.UpdateClient;

public sealed class UpdateClientCommandValidator : AbstractValidator<UpdateClientCommand>
{
    public UpdateClientCommandValidator()
    {
        RuleFor(x => x.ClientId).NotEmpty();

        When(x => x.VipLevel is not null, () =>
        {
            RuleFor(x => x.VipLevel!)
                .MaximumLength(50);
        });

        When(x => x.BlacklistReason is not null, () =>
        {
            RuleFor(x => x.BlacklistReason!)
                .MaximumLength(500);
        });
    }
}

