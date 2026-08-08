using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Employees.Commands.DeleteEmployeePromotion;

public sealed record DeleteEmployeePromotionCommand(Guid EmployeeId, Guid PromotionId) : IRequest<Result>;
