using Ardalis.Result;
using Booknova.Application.Calendar.Commands.CreateBlockedSlot;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Calendar.Queries.GetBlockedSlots;

public sealed class GetBlockedSlotsQueryHandler(IBlockedSlotRepository blockedSlotRepository)
    : IRequestHandler<GetBlockedSlotsQuery, Result<IList<BlockedSlotDto>>>
{
    public async Task<Result<IList<BlockedSlotDto>>> Handle(GetBlockedSlotsQuery request, CancellationToken ct)
    {
        var slots = await blockedSlotRepository.GetBySalonAndDateAsync(request.SalonId, request.Date, ct);

        var dtos = slots
            .Select(s => new BlockedSlotDto(s.Id, s.SalonId, s.EmployeeId, s.TimeSlot.Start, s.TimeSlot.End, s.Reason))
            .ToList();

        return Result.Success<IList<BlockedSlotDto>>(dtos);
    }
}
