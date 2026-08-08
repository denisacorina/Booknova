using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Bookings.ValueObjects;
using Booknova.Domain.Calendar;
using MediatR;

namespace Booknova.Application.Calendar.Commands.CreateBlockedSlot;

public sealed class CreateBlockedSlotCommandHandler(
    IBlockedSlotRepository blockedSlotRepository,
    ICurrentTenantService currentTenant,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateBlockedSlotCommand, Result<BlockedSlotDto>>
{
    public async Task<Result<BlockedSlotDto>> Handle(CreateBlockedSlotCommand request, CancellationToken ct)
    {
        var tenantId = currentTenant.GetTenantIdOrThrow();

        TimeSlot timeSlot;
        try
        {
            timeSlot = new TimeSlot(request.StartsAt, request.EndsAt);
        }
        catch (ArgumentException ex)
        {
            return Result.Invalid(new ValidationError(ex.Message));
        }

        var slot = new BlockedSlot(tenantId, request.SalonId, request.EmployeeId, timeSlot, request.Reason);

        await blockedSlotRepository.AddAsync(slot, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(new BlockedSlotDto(
            slot.Id,
            slot.SalonId,
            slot.EmployeeId,
            slot.TimeSlot.Start,
            slot.TimeSlot.End,
            slot.Reason));
    }
}
