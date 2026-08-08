using FluentValidation;

namespace Booknova.Application.Calendar.Commands.DeleteBlockedSlot;

public sealed class DeleteBlockedSlotCommandValidator : AbstractValidator<DeleteBlockedSlotCommand>
{
    public DeleteBlockedSlotCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
    }
}
