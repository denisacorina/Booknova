using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Application.Services.Queries.GetServices;
using Booknova.Domain.Employees.Enums;
using Booknova.Domain.Services;
using Booknova.Domain.Services.ValueObjects;
using Booknova.Domain.Shared.ValueObjects;
using MediatR;

namespace Booknova.Application.Services.Commands.UpdateService;

public sealed class UpdateServiceCommandHandler(
    IRepository<Domain.Services.Service> serviceRepository,
    IServiceCategoryRepository categoryRepository,
    IEmployeeRepository employeeRepository,
    ICurrentUserService currentUser,
    ICurrentTenantService currentTenant,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateServiceCommand, Result<ServiceDto>>
{
    public async Task<Result<ServiceDto>> Handle(UpdateServiceCommand request, CancellationToken ct)
    {
        var service = await serviceRepository.GetByIdAsync(request.ServiceId, ct);
        if (service is null) return Result.NotFound("Service not found");

        if (currentUser.Roles.Contains("Employee"))
        {
            if (!currentUser.UserId.HasValue)
                return Result.Unauthorized();

            var employee = await employeeRepository.GetByUserIdAsync(currentUser.UserId.Value, ct);
            if (employee is null)
                return Result.Forbidden("Employee account is not linked.");
            if (employee.EmployeeType != EmployeeType.RoomRenter)
                return Result.Forbidden("Only room-renter employees can manage service catalog.");
            if (employee.SalonId != service.SalonId)
                return Result.Forbidden("Employee can only manage services for their own salon.");
        }

        var categoryName = request.Category.Trim();
        var category = await categoryRepository.GetBySalonAndNameAsync(service.SalonId, categoryName, ct);
        if (category is null)
        {
            category = new ServiceCategory(currentTenant.GetTenantIdOrThrow(), service.SalonId, categoryName, "#7C3AED");
            await categoryRepository.AddAsync(category, ct);
        }

        service.Update(
            request.Name.Trim(),
            string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            new Duration(request.DurationMinutes),
            new Duration(request.BufferMinutes));
        service.UpdatePrice(new Money(request.Price, service.Price.Currency));

        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(new ServiceDto(
            service.Id,
            service.Name,
            category.Name,
            service.TotalDuration.Minutes,
            service.Price.Amount,
            service.IsActive));
    }
}
