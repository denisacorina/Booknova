using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Employees.Commands.RemoveEmployeeHoliday;

public sealed record RemoveEmployeeHolidayCommand(Guid EmployeeId, Guid HolidayId) : IRequest<Result>;
