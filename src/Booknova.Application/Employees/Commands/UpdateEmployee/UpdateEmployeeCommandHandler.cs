using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Application.Employees.Queries.GetEmployees;
using Booknova.Domain.Employees.Enums;
using Booknova.Domain.Employees.ValueObjects;
using Booknova.Domain.Shared.ValueObjects;
using MediatR;

namespace Booknova.Application.Employees.Commands.UpdateEmployee;

public sealed class UpdateEmployeeCommandHandler(
    IEmployeeRepository employeeRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateEmployeeCommand, Result<EmployeeDto>>
{
    public async Task<Result<EmployeeDto>> Handle(UpdateEmployeeCommand request, CancellationToken ct)
    {
        var employee = await employeeRepository.GetWithScheduleAsync(request.EmployeeId, ct);
        if (employee is null) return Result.NotFound("Employee not found");

        employee.Update(
            request.FirstName.Trim(),
            request.LastName.Trim(),
            string.IsNullOrWhiteSpace(request.Phone) ? null : new PhoneNumber(request.Phone.Trim()),
            employee.AvatarUrl,
            string.IsNullOrWhiteSpace(request.Specialty) ? null : request.Specialty.Trim());

        if (!string.IsNullOrWhiteSpace(request.EmployeeType) &&
            Enum.TryParse<EmployeeType>(request.EmployeeType, ignoreCase: true, out var employeeType))
        {
            employee.SetEmployeeType(employeeType);
        }

        if (request.CommissionPercentage.HasValue)
            employee.SetCommission(new Domain.Employees.ValueObjects.Commission(request.CommissionPercentage.Value));

        if (request.UseSalonAdvancePaymentPolicy == true)
        {
            employee.UseSalonAdvancePaymentPolicy();
        }
        else if (request.UseSalonAdvancePaymentPolicy == false)
        {
            employee.SetAdvancePaymentPolicy(
                request.RequiresAdvancePayment ?? false,
                request.AdvancePaymentAmount ?? 0);
        }

        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(new EmployeeDto(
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
            employee.AdvancePaymentAmount ?? 0));
    }
}
