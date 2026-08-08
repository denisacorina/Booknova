using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Employees;
using Booknova.Domain.Employees.Enums;
using Booknova.Domain.Employees.ValueObjects;
using Booknova.Domain.Shared.ValueObjects;
using MediatR;

namespace Booknova.Application.Employees.Commands.CreateEmployee;

public sealed class CreateEmployeeCommandHandler(
    IEmployeeRepository employeeRepository,
    ISalonRepository salonRepository,
    IEmployeeOnboardingService onboardingService,
    ICurrentTenantService currentTenant,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateEmployeeCommand, Result<EmployeeDto>>
{
    public async Task<Result<EmployeeDto>> Handle(CreateEmployeeCommand request, CancellationToken ct)
    {
        var tenantId = currentTenant.GetTenantIdOrThrow();
        var salon = await salonRepository.GetWithLocationsAsync(request.SalonId, ct);
        if (salon is null)
            return Result.NotFound("Salon was not found");

        var employee = new Employee(
            tenantId,
            salon.Id,
            request.FirstName.Trim(),
            request.LastName.Trim());

        employee.Update(
            request.FirstName.Trim(),
            request.LastName.Trim(),
            CreatePhone(request.Phone),
            avatarUrl: null,
            string.IsNullOrWhiteSpace(request.Specialty) ? null : request.Specialty.Trim());
        if (Enum.TryParse<EmployeeType>(request.EmployeeType, ignoreCase: true, out var employeeType))
            employee.SetEmployeeType(employeeType);
        employee.SetCommission(new Commission(0));

        var mainLocation = salon.Locations.FirstOrDefault(location => location.IsMainLocation)
            ?? salon.Locations.FirstOrDefault();

        if (request.CreateDefaultSchedule && mainLocation is not null)
        {
            foreach (var day in WorkingDays)
                employee.SetSchedule(mainLocation.Id, day, new TimeOnly(9, 0), new TimeOnly(18, 0));
        }

        await employeeRepository.AddAsync(employee, ct);
        await unitOfWork.SaveChangesAsync(ct);

        if (request.SendInviteEmail && !string.IsNullOrWhiteSpace(request.InviteEmail))
        {
            await onboardingService.SendEmployeeOnboardingInviteAsync(
                request.InviteEmail.Trim(),
                employee.FullName,
                salon.Name,
                ct);
        }

        return Result.Success(new EmployeeDto(
            employee.Id,
            employee.FullName,
            employee.Specialty ?? "Staff",
            employee.Phone?.Value,
            employee.IsActive));
    }

    private static readonly DayOfWeek[] WorkingDays =
    [
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday
    ];

    private static PhoneNumber? CreatePhone(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : new PhoneNumber(value.Trim());
}
