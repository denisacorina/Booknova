using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Employees.Commands.DeleteEmployeePromotion;

public sealed class DeleteEmployeePromotionCommandHandler(
    IEmployeePromotionRepository promotionRepo,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteEmployeePromotionCommand, Result>
{
    public async Task<Result> Handle(DeleteEmployeePromotionCommand request, CancellationToken ct)
    {
        var promo = await promotionRepo.GetByIdAsync(request.PromotionId, ct);
        if (promo is null || promo.EmployeeId != request.EmployeeId)
            return Result.NotFound("Promotion not found");

        promotionRepo.Delete(promo);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
