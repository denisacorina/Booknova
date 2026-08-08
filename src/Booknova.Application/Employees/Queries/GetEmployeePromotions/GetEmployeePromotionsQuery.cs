using Ardalis.Result;
using Booknova.Domain.Marketplace;
using MediatR;

namespace Booknova.Application.Employees.Queries.GetEmployeePromotions;

public sealed record GetEmployeePromotionsQuery(Guid EmployeeId)
    : IRequest<Result<IList<EmployeeServicePromotion>>>;
