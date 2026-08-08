using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Employees.Queries.GetEmployees;

public sealed record GetEmployeesQuery(Guid SalonId) : IRequest<Result<IList<EmployeeDto>>>;

public sealed record EmployeeDto(
    Guid Id,
    string FullName,
    string Role,
    string? Phone,
    bool IsActive,
    IList<EmployeeScheduleDto> Schedule,
    string? Specialty = null,
    string EmployeeType = "Employed",
    decimal CommissionPercentage = 0,
    bool UsesSalonAdvancePaymentPolicy = true,
    bool RequiresAdvancePayment = false,
    decimal AdvancePaymentAmount = 0);

public sealed record EmployeeScheduleDto(string Day, string StartsAt, string EndsAt);
