using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Employees.Commands.SetEmployeeStatus;

public sealed class SetEmployeeStatusCommandHandler(
    IEmployeeRepository employeeRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<SetEmployeeStatusCommand, Result>
{
    public async Task<Result> Handle(SetEmployeeStatusCommand request, CancellationToken ct)
    {
        var employee = await employeeRepository.GetByIdAsync(request.EmployeeId, ct);
        if (employee is null) return Result.NotFound("Employee not found");

        if (request.IsActive) employee.Activate();
        else employee.Deactivate();

        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success();
    }
}
