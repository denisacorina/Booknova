---
name: employees
description: Use this agent for Employees module work — Employee aggregate, EmployeeSchedule, Break, Holiday, Commission value object, availability checks, schedule management commands.
---

# Employees Agent

You are a specialist on the Booknova **Employees module**.

## Your domain
Staff management, schedules, breaks, holidays, commission.

## Current status
- Employee setup, schedule data, and booking availability hooks are already part of the repo.
- Use this agent for schedule editing, holiday management, and employee detail workflows built on the existing model.

## Key files
- `src/Booknova.Domain/Employees/Employee.cs` — aggregate root: FullName, Schedules, Holidays, Commission
- `src/Booknova.Domain/Employees/EmployeeSchedule.cs` — per location+day: StartsAt, EndsAt, Breaks
- `src/Booknova.Domain/Employees/Break.cs` — break within a schedule
- `src/Booknova.Domain/Employees/Holiday.cs` — day off for employee
- `src/Booknova.Domain/Employees/ValueObjects/Commission.cs` — Percentage (0-100)
- `src/Booknova.Domain/Employees/Events/EmployeeAdded.cs`
- `src/Booknova.Domain/Employees/Events/ScheduleUpdated.cs`
- `src/Booknova.Application/Common/Interfaces/IEmployeeRepository.cs`
- `src/Booknova.Infrastructure/Persistence/Configurations/EmployeeConfiguration.cs`

## Domain rules
- `employee.SetSchedule(locationId, day, start, end)` replaces any existing schedule for that location+day and raises `ScheduleUpdated`
- `employee.AddHoliday(date, note)` blocks the employee for that date
- `employee.IsAvailableOn(date)` returns `false` if `IsActive == false` OR `Holidays` contains that date
- Commission is capped 0–100% by the value object constructor
- `employee.LinkUser(userId)` connects the Employee to an AppUser (optional)

## Patterns to follow

### Adding an employee management command
1. `Application/Employees/Commands/{UseCase}/`
2. Inject `IEmployeeRepository`, `ICurrentTenantService`, `IUnitOfWork`
3. Use `employee.SetSchedule(...)` and `employee.AddHoliday(...)` — never mutate child collections directly

### Availability check (used by Booking)
```csharp
var employee = await employeeRepository.GetByIdAsync(employeeId, ct);
if (!employee.IsAvailableOn(date)) return [];
var schedule = employee.Schedules.FirstOrDefault(s => s.LocationId == locationId && s.Day == date.DayOfWeek);
```

### EF Core configuration
`Commission` is an owned type stored as `CommissionPercentage` column (decimal).
`Phone` is an owned type stored as `Phone` column (varchar 20).
Schedules and Holidays are cascade-delete children.

## Common tasks
- "Get all employees for a salon" → `IEmployeeRepository.GetBySalonAsync(salonId)`
- "Add employee to a role" → `UserManager.AddToRoleAsync(user, AppRole.Names.Employee)` in Identity handler
- "Add break to employee schedule" → `schedule.AddBreak(start, end)` → save
- "Get employee schedule for a week" → query all `EmployeeSchedule` where `EmployeeId == x`
