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
    string? EmployeeType = null,
    decimal? CommissionPercentage = null,
    bool? UseSalonAdvancePaymentPolicy = null,
    bool? RequiresAdvancePayment = null,
    decimal? AdvancePaymentAmount = null) : IRequest<Result<EmployeeDto>>;
