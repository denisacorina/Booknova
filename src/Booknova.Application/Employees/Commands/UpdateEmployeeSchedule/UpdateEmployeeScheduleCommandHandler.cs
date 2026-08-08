using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Application.Employees.Queries.GetEmployees;
using MediatR;

namespace Booknova.Application.Employees.Commands.UpdateEmployeeSchedule;

public sealed class UpdateEmployeeScheduleCommandHandler(
    IEmployeeRepository employeeRepository,
    ISalonRepository salonRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateEmployeeScheduleCommand, Result<EmployeeDto>>
{
    public async Task<Result<EmployeeDto>> Handle(UpdateEmployeeScheduleCommand request, CancellationToken ct)
    {
        var employee = await employeeRepository.GetWithScheduleAsync(request.EmployeeId, ct);
        if (employee is null) return Result.NotFound("Employee not found");

        var salon = await salonRepository.GetWithLocationsAsync(employee.SalonId, ct);
        var locationId = employee.Schedules.FirstOrDefault()?.LocationId
            ?? salon?.Locations.FirstOrDefault(l => l.IsMainLocation)?.Id
            ?? salon?.Locations.FirstOrDefault()?.Id;

        if (locationId is null) return Result.Error("Salon has no location for scheduling");

        foreach (var item in request.Schedule)
        {
            if (!Enum.TryParse<DayOfWeek>(item.Day, ignoreCase: true, out var day))
                return Result.Invalid(new ValidationError($"Invalid day: {item.Day}"));

            if (item.IsOff)
            {
                employee.ClearSchedule(locationId.Value, day);
                continue;
            }

            if (!TimeOnly.TryParse(item.StartsAt, out var startsAt) ||
                !TimeOnly.TryParse(item.EndsAt, out var endsAt) ||
                endsAt <= startsAt)
                return Result.Invalid(new ValidationError($"Invalid schedule for {item.Day}"));

            employee.SetSchedule(locationId.Value, day, startsAt, endsAt);
        }

        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(new EmployeeDto(
            employee.Id,
            employee.FullName,
            employee.Specialty ?? "Staff",
            employee.Phone?.Value,
            employee.IsActive,
            employee.Schedules
                .OrderBy(s => s.Day)
                .Select(s => new EmployeeScheduleDto(
                    s.Day.ToString(),
                    s.StartsAt.ToString("HH:mm"),
                    s.EndsAt.ToString("HH:mm")))
                .ToList(),
            employee.Specialty,
            employee.EmployeeType.ToString(),
            employee.Commission.Percentage,
            employee.RequiresAdvancePaymentOverride is null,
            employee.RequiresAdvancePaymentOverride ?? false,
            employee.AdvancePaymentAmount ?? 0));
    }
}
