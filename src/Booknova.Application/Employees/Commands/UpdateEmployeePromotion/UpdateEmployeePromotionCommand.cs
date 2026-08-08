using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Employees.Commands.UpdateEmployeePromotion;

public sealed record UpdateEmployeePromotionCommand(
    Guid EmployeeId,
    Guid PromotionId,
    string Title,
    decimal DiscountPercent,
    DateTime StartsAt,
    DateTime EndsAt,
    bool IsActive) : IRequest<Result>;
