using Ardalis.Result;
using Booknova.Application.Employees.Commands.AddEmployeeHoliday;
using MediatR;

namespace Booknova.Application.Employees.Queries.GetEmployeeHolidays;

public sealed record GetEmployeeHolidaysQuery(Guid EmployeeId) : IRequest<Result<IList<HolidayDto>>>;
