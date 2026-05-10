using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;
using Microsoft.Extensions.Caching.Distributed;

namespace Booknova.Application.Bookings.Commands.ReleaseHold;

public sealed class ReleaseHoldCommandHandler(
    ITemporaryHoldRepository holdRepository,
    ICurrentTenantService currentTenant,
    IDistributedCache cache,
    IUnitOfWork unitOfWork)
    : IRequestHandler<ReleaseHoldCommand, Result>
{
    public async Task<Result> Handle(ReleaseHoldCommand request, CancellationToken ct)
    {
        var hold = await holdRepository.GetBySessionKeyAsync(request.SessionKey, ct);
        if (hold is null)
            return Result.NotFound("Hold not found");

        var tenantId = currentTenant.GetTenantIdOrThrow();
        var redisKey = $"hold:{tenantId}:{hold.EmployeeId}:{hold.TimeSlot.Start:O}";

        holdRepository.Delete(hold);
        await unitOfWork.SaveChangesAsync(ct);

        await cache.RemoveAsync(redisKey, ct);

        return Result.Success();
    }
}
