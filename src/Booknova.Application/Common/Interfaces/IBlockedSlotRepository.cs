using Booknova.Domain.Calendar;

namespace Booknova.Application.Common.Interfaces;

public interface IBlockedSlotRepository
{
    Task<IList<BlockedSlot>> GetBySalonAndDateAsync(Guid salonId, DateOnly date, CancellationToken ct = default);
    Task<IList<BlockedSlot>> GetBySalonAndDateRangeAsync(Guid salonId, DateOnly from, DateOnly to, CancellationToken ct = default);
    Task AddAsync(BlockedSlot slot, CancellationToken ct = default);
    void Delete(BlockedSlot slot);
    Task<BlockedSlot?> GetByIdAsync(Guid id, CancellationToken ct = default);
}
