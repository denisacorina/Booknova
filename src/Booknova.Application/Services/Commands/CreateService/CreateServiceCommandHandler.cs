using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Employees.Enums;
using Booknova.Domain.Services;
using Booknova.Domain.Services.ValueObjects;
using Booknova.Domain.Shared.ValueObjects;
using MediatR;

namespace Booknova.Application.Services.Commands.CreateService;

public sealed class CreateServiceCommandHandler(
    IServiceRepository serviceRepository,
    IServiceCategoryRepository categoryRepository,
    ISalonRepository salonRepository,
    IEmployeeRepository employeeRepository,
    ICurrentUserService currentUser,
    ICurrentTenantService currentTenant,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateServiceCommand, Result<ServiceDto>>
{
    public async Task<Result<ServiceDto>> Handle(CreateServiceCommand request, CancellationToken ct)
    {
        if (currentUser.Roles.Contains("Employee"))
        {
            if (!currentUser.UserId.HasValue)
                return Result.Unauthorized();

            var employee = await employeeRepository.GetByUserIdAsync(currentUser.UserId.Value, ct);
            if (employee is null)
                return Result.Forbidden("Employee account is not linked.");
            if (employee.EmployeeType != EmployeeType.RoomRenter)
                return Result.Forbidden("Only room-renter employees can manage service catalog.");
            if (employee.SalonId != request.SalonId)
                return Result.Forbidden("Employee can only manage services for their own salon.");
        }

        var tenantId = currentTenant.GetTenantIdOrThrow();
        var salon = await salonRepository.GetByIdAsync(request.SalonId, ct);
        if (salon is null)
            return Result.NotFound("Salon was not found");

        var categoryName = request.Category.Trim();
        var category = await categoryRepository.GetBySalonAndNameAsync(salon.Id, categoryName, ct);
        if (category is null)
        {
            category = new ServiceCategory(tenantId, salon.Id, categoryName, "#7C3AED");
            await categoryRepository.AddAsync(category, ct);
        }

        var service = new Domain.Services.Service(
            tenantId,
            salon.Id,
            category.Id,
            request.Name.Trim(),
            new Money(request.Price, "USD"),
            new Duration(request.DurationMinutes));

        service.Update(
            request.Name.Trim(),
            string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            new Duration(request.DurationMinutes),
            new Duration(request.BufferMinutes));

        await serviceRepository.AddAsync(service, ct);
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
