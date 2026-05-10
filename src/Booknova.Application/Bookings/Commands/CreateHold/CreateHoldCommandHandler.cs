using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Bookings;
using Booknova.Domain.Bookings.ValueObjects;
using MediatR;
using Microsoft.Extensions.Caching.Distributed;

namespace Booknova.Application.Bookings.Commands.CreateHold;

public sealed class CreateHoldCommandHandler(
    ITemporaryHoldRepository holdRepository,
    IBookingRepository bookingRepository,
    IEmployeeRepository employeeRepository,
    ICurrentTenantService currentTenant,
    IDistributedCache cache,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateHoldCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateHoldCommand request, CancellationToken ct)
    {
        var tenantId = currentTenant.GetTenantIdOrThrow();

        var employee = await employeeRepository.GetByIdAsync(request.EmployeeId, ct);
        if (employee is null)
            return Result.NotFound("Employee not found");

        var date = DateOnly.FromDateTime(request.StartsAt);
        if (!employee.IsAvailableOn(date))
            return Result.Conflict("Employee is not available on the selected date");

        var timeSlot = new TimeSlot(request.StartsAt, request.EndsAt);

        var hasBookingOverlap = await bookingRepository.HasOverlapAsync(request.EmployeeId, timeSlot, ct: ct);
        if (hasBookingOverlap)
            return Result.Conflict("The selected time slot is no longer available");

        var hasHoldOverlap = await holdRepository.HasActiveOverlapAsync(
            request.EmployeeId, timeSlot, excludeSessionKey: request.SessionKey, ct);
        if (hasHoldOverlap)
            return Result.Conflict("The selected time slot is currently held by another user");

        var hold = new TemporaryHold(tenantId, request.EmployeeId, request.ServiceId, timeSlot, request.SessionKey);
        await holdRepository.AddAsync(hold, ct);
        await unitOfWork.SaveChangesAsync(ct);

        var redisKey = $"hold:{tenantId}:{request.EmployeeId}:{request.StartsAt:O}";
        var cacheOptions = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
        };
        await cache.SetStringAsync(redisKey, hold.Id.ToString(), cacheOptions, ct);

        return Result.Success(hold.Id);
    }
}
