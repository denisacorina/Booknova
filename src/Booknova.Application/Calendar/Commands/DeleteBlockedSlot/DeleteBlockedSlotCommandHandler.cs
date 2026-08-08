using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Calendar.Commands.DeleteBlockedSlot;

public sealed class DeleteBlockedSlotCommandHandler(
    IBlockedSlotRepository blockedSlotRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteBlockedSlotCommand, Result>
{
    public async Task<Result> Handle(DeleteBlockedSlotCommand request, CancellationToken ct)
    {
        var slot = await blockedSlotRepository.GetByIdAsync(request.Id, ct);
        if (slot is null) return Result.NotFound("Blocked slot not found.");

        blockedSlotRepository.Delete(slot);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success();
    }
}
