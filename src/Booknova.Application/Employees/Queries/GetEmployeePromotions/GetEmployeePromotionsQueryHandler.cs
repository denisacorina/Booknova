using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Marketplace;
using MediatR;

namespace Booknova.Application.Employees.Queries.GetEmployeePromotions;

public sealed class GetEmployeePromotionsQueryHandler(IEmployeePromotionRepository promotionRepo)
    : IRequestHandler<GetEmployeePromotionsQuery, Result<IList<EmployeeServicePromotion>>>
{
    public async Task<Result<IList<EmployeeServicePromotion>>> Handle(
        GetEmployeePromotionsQuery request, CancellationToken ct)
    {
        var promotions = await promotionRepo.GetByEmployeeAsync(request.EmployeeId, ct);
        return Result.Success(promotions);
    }
}
