using Ardalis.Result;
using Booknova.Application.Employees.Queries.GetEmployees;
using MediatR;

namespace Booknova.Application.Employees.Commands.UpdateEmployeeSchedule;

public sealed record UpdateEmployeeScheduleCommand(
    Guid EmployeeId,
    IList<EmployeeScheduleInput> Schedule) : IRequest<Result<EmployeeDto>>;

public sealed record EmployeeScheduleInput(string Day, string StartsAt, string EndsAt, bool IsOff);
