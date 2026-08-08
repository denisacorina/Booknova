using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Application.Employees.Commands.AddEmployeeHoliday;
using MediatR;

namespace Booknova.Application.Employees.Queries.GetEmployeeHolidays;

public sealed class GetEmployeeHolidaysQueryHandler(
    IEmployeeRepository employeeRepository,
    ICurrentTenantService currentTenant)
    : IRequestHandler<GetEmployeeHolidaysQuery, Result<IList<HolidayDto>>>
{
    public async Task<Result<IList<HolidayDto>>> Handle(GetEmployeeHolidaysQuery request, CancellationToken ct)
    {
        currentTenant.GetTenantIdOrThrow();

        var employee = await employeeRepository.GetWithScheduleAsync(request.EmployeeId, ct);
        if (employee is null)
            return Result.NotFound("Employee was not found.");

        IList<HolidayDto> holidays = employee.Holidays
            .OrderBy(h => h.Date)
            .Select(h => new HolidayDto(h.Id, h.Date, h.Note))
            .ToList();

        return Result.Success(holidays);
    }
}
