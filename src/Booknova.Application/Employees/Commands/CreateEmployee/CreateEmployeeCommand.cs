using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Employees.Commands.CreateEmployee;

public sealed record CreateEmployeeCommand(
    Guid SalonId,
    string FirstName,
    string LastName,
    string? Phone,
    string? Specialty,
    string EmployeeType,
    bool CreateDefaultSchedule,
    bool SendInviteEmail,
    string? InviteEmail) : IRequest<Result<EmployeeDto>>;

public sealed record EmployeeDto(Guid Id, string FullName, string Role, string? Phone, bool IsActive);
