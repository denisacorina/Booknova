using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Employees.Commands.RemoveEmployeeHoliday;

public sealed class RemoveEmployeeHolidayCommandHandler(
    IEmployeeRepository employeeRepository,
    ICurrentTenantService currentTenant,
    IUnitOfWork unitOfWork)
    : IRequestHandler<RemoveEmployeeHolidayCommand, Result>
{
    public async Task<Result> Handle(RemoveEmployeeHolidayCommand request, CancellationToken ct)
    {
        currentTenant.GetTenantIdOrThrow();

        var employee = await employeeRepository.GetWithScheduleAsync(request.EmployeeId, ct);
        if (employee is null)
            return Result.NotFound("Employee was not found.");

        var holiday = employee.Holidays.FirstOrDefault(h => h.Id == request.HolidayId);
        if (holiday is null)
            return Result.NotFound("Holiday was not found.");

        employee.RemoveHoliday(request.HolidayId);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }
}
