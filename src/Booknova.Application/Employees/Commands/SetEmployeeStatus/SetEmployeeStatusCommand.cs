using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Employees.Commands.SetEmployeeStatus;

public sealed record SetEmployeeStatusCommand(Guid EmployeeId, bool IsActive) : IRequest<Result>;
