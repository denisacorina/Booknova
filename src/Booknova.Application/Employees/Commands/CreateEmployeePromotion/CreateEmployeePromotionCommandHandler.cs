using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Marketplace;
using MediatR;

namespace Booknova.Application.Employees.Commands.CreateEmployeePromotion;

public sealed class CreateEmployeePromotionCommandHandler(
    IEmployeeRepository employeeRepo,
    IServiceRepository serviceRepo,
    IEmployeePromotionRepository promotionRepo,
    ICurrentTenantService tenantService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateEmployeePromotionCommand, Result<EmployeeServicePromotion>>
{
    public async Task<Result<EmployeeServicePromotion>> Handle(
        CreateEmployeePromotionCommand request, CancellationToken ct)
    {
        var startsAtUtc = NormalizeToUtc(request.StartsAt);
        var endsAtUtc = NormalizeToUtc(request.EndsAt);

        var employee = await employeeRepo.GetByIdAsync(request.EmployeeId, ct);
        if (employee is null)
            return Result.NotFound("Employee not found");

        var service = await serviceRepo.GetByIdAsync(request.ServiceId, ct);
        if (service is null || service.SalonId != employee.SalonId)
            return Result.Invalid(new ValidationError("Service does not belong to employee's salon"));

        var existingPromotions = await promotionRepo.GetByEmployeeAsync(request.EmployeeId, ct);
        var hasOverlappingPromotion = existingPromotions.Any(p =>
            p.ServiceId == request.ServiceId &&
            p.IsActive &&
            startsAtUtc < p.EndsAt &&
            endsAtUtc > p.StartsAt);

        if (hasOverlappingPromotion)
            return Result.Conflict("An active promotion already exists for this service in the selected date range.");

        var promo = new EmployeeServicePromotion(
            tenantService.GetTenantIdOrThrow(),
            request.EmployeeId,
            request.ServiceId,
            request.Title,
            request.DiscountPercent,
            startsAtUtc,
            endsAtUtc);

        await promotionRepo.AddAsync(promo, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return Result.Success(promo);
    }

    private static DateTime NormalizeToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}
