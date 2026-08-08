using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Calendar;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Infrastructure.Persistence.Repositories;

public class BlockedSlotRepository(AppDbContext db) : IBlockedSlotRepository
{
    public async Task<IList<BlockedSlot>> GetBySalonAndDateAsync(
        Guid salonId, DateOnly date, CancellationToken ct = default)
    {
        var dayStart = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var dayEnd   = date.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        return await db.BlockedSlots
            .Where(s => s.SalonId == salonId
                     && s.TimeSlot.Start < dayEnd
                     && s.TimeSlot.End   > dayStart)
            .ToListAsync(ct);
    }

    public async Task<IList<BlockedSlot>> GetBySalonAndDateRangeAsync(
        Guid salonId, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var rangeStart = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var rangeEnd   = to.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        return await db.BlockedSlots
            .Where(s => s.SalonId == salonId
                     && s.TimeSlot.Start < rangeEnd
                     && s.TimeSlot.End   > rangeStart)
            .ToListAsync(ct);
    }

    public async Task AddAsync(BlockedSlot slot, CancellationToken ct = default) =>
        await db.BlockedSlots.AddAsync(slot, ct);

    public void Delete(BlockedSlot slot) =>
        db.BlockedSlots.Remove(slot);

    public async Task<BlockedSlot?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await db.BlockedSlots.FindAsync([id], ct);
}
