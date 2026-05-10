using Ardalis.Result;
using Booknova.Application.Employees.Queries.GetEmployees;
using MediatR;

namespace Booknova.Application.Employees.Commands.UpdateEmployee;

public sealed record UpdateEmployeeCommand(
    Guid EmployeeId,
    string FirstName,
    string LastName,
    string? Phone,
    string? Specialty = null,
    decimal? CommissionPercentage = null) : IRequest<Result<EmployeeDto>>;
