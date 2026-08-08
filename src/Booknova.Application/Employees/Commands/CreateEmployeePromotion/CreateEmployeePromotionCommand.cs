using Ardalis.Result;
using Booknova.Domain.Marketplace;
using MediatR;

namespace Booknova.Application.Employees.Commands.CreateEmployeePromotion;

public sealed record CreateEmployeePromotionCommand(
    Guid EmployeeId,
    Guid ServiceId,
    string Title,
    decimal DiscountPercent,
    DateTime StartsAt,
    DateTime EndsAt) : IRequest<Result<EmployeeServicePromotion>>;
