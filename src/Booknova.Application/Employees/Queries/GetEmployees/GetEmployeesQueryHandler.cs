using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Employees.Queries.GetEmployees;

public sealed class GetEmployeesQueryHandler(IEmployeeRepository employeeRepository)
    : IRequestHandler<GetEmployeesQuery, Result<IList<EmployeeDto>>>
{
    public async Task<Result<IList<EmployeeDto>>> Handle(GetEmployeesQuery request, CancellationToken ct)
    {
        var employees = await employeeRepository.GetBySalonAsync(request.SalonId, ct);

        var items = employees
            .OrderBy(employee => employee.FullName)
            .Select(employee => new EmployeeDto(
                employee.Id,
                employee.FullName,
                employee.Specialty ?? "Staff",
                employee.Phone?.Value,
                employee.IsActive,
                employee.Schedules
                    .OrderBy(schedule => schedule.Day)
                    .Select(schedule => new EmployeeScheduleDto(
                        schedule.Day.ToString(),
                        schedule.StartsAt.ToString("HH:mm"),
                        schedule.EndsAt.ToString("HH:mm")))
                    .ToList(),
                employee.Specialty,
                employee.EmployeeType.ToString(),
                employee.Commission.Percentage,
                employee.RequiresAdvancePaymentOverride is null,
                employee.RequiresAdvancePaymentOverride ?? false,
                employee.AdvancePaymentAmount ?? 0))
            .ToList();

        return Result.Success<IList<EmployeeDto>>(items);
    }
}
