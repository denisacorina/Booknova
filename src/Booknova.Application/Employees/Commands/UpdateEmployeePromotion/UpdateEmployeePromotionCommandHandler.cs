using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Employees.Commands.UpdateEmployeePromotion;

public sealed class UpdateEmployeePromotionCommandHandler(
    IEmployeePromotionRepository promotionRepo,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateEmployeePromotionCommand, Result>
{
    public async Task<Result> Handle(UpdateEmployeePromotionCommand request, CancellationToken ct)
    {
        var startsAtUtc = NormalizeToUtc(request.StartsAt);
        var endsAtUtc = NormalizeToUtc(request.EndsAt);

        var promo = await promotionRepo.GetByIdAsync(request.PromotionId, ct);
        if (promo is null || promo.EmployeeId != request.EmployeeId)
            return Result.NotFound("Promotion not found");

        if (endsAtUtc <= startsAtUtc)
            return Result.Invalid(new ValidationError("Promotion end must be after start"));

        if (request.IsActive)
        {
            var existingPromotions = await promotionRepo.GetByEmployeeAsync(request.EmployeeId, ct);
            var hasOverlappingPromotion = existingPromotions.Any(p =>
                p.Id != promo.Id &&
                p.ServiceId == promo.ServiceId &&
                p.IsActive &&
                startsAtUtc < p.EndsAt &&
                endsAtUtc > p.StartsAt);

            if (hasOverlappingPromotion)
                return Result.Conflict("Another active promotion already overlaps this date range for the same service.");
        }

        promo.Update(request.Title, request.DiscountPercent, startsAtUtc, endsAtUtc, request.IsActive);
        promotionRepo.Update(promo);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }

    private static DateTime NormalizeToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
