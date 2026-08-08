using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Employees.Commands.AddEmployeeHoliday;

public sealed class AddEmployeeHolidayCommandHandler(
    IEmployeeRepository employeeRepository,
    ICurrentTenantService currentTenant,
    IUnitOfWork unitOfWork)
    : IRequestHandler<AddEmployeeHolidayCommand, Result<HolidayDto>>
{
    public async Task<Result<HolidayDto>> Handle(AddEmployeeHolidayCommand request, CancellationToken ct)
    {
        currentTenant.GetTenantIdOrThrow();

        var employee = await employeeRepository.GetWithScheduleAsync(request.EmployeeId, ct);
        if (employee is null)
            return Result.NotFound("Employee was not found.");

        if (employee.Holidays.Any(h => h.Date == request.Date))
            return Result.Conflict("Holiday already exists for the selected date.");

        var holiday = employee.AddHoliday(request.Date, request.Note);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(new HolidayDto(holiday.Id, holiday.Date, holiday.Note));
    }
}
