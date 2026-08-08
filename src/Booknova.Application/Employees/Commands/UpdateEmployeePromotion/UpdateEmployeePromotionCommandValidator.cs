using FluentValidation;

namespace Booknova.Application.Employees.Commands.UpdateEmployeePromotion;

public sealed class UpdateEmployeePromotionCommandValidator : AbstractValidator<UpdateEmployeePromotionCommand>
{
    public UpdateEmployeePromotionCommandValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.PromotionId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.DiscountPercent).InclusiveBetween(0, 100);
        RuleFor(x => x.EndsAt)
            .GreaterThan(x => x.StartsAt)
            .WithMessage("Promotion end must be after start.");
    }
}

