using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Employees.Commands.AddEmployeeHoliday;

public sealed record AddEmployeeHolidayCommand(Guid EmployeeId, DateOnly Date, string? Note)
    : IRequest<Result<HolidayDto>>;

public sealed record HolidayDto(Guid Id, DateOnly Date, string? Note);
