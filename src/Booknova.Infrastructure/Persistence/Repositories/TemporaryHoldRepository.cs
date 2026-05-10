using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Bookings;
using Booknova.Domain.Bookings.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Infrastructure.Persistence.Repositories;

public class TemporaryHoldRepository(AppDbContext db)
    : BaseRepository<TemporaryHold>(db), ITemporaryHoldRepository
{
    public async Task<IList<TemporaryHold>> GetActiveByEmployeeAndDateAsync(
        Guid employeeId, DateOnly date, CancellationToken ct = default)
    {
        var dayStart = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var dayEnd   = date.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);
        var now      = DateTime.UtcNow;

        return await Db.TemporaryHolds
            .Where(h => h.EmployeeId == employeeId
                     && h.ExpiresAt > now
                     && h.TimeSlot.Start >= dayStart
                     && h.TimeSlot.Start <= dayEnd)
            .ToListAsync(ct);
    }

    public async Task<TemporaryHold?> GetBySessionKeyAsync(string sessionKey, CancellationToken ct = default) =>
        await Db.TemporaryHolds
            .FirstOrDefaultAsync(h => h.SessionKey == sessionKey, ct);

    public async Task<bool> HasActiveOverlapAsync(
        Guid employeeId, TimeSlot timeSlot, string? excludeSessionKey = null, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        var query = Db.TemporaryHolds
            .Where(h => h.EmployeeId == employeeId
                     && h.ExpiresAt > now
                     && h.TimeSlot.Start < timeSlot.End
                     && h.TimeSlot.End > timeSlot.Start);

        if (excludeSessionKey is not null)
            query = query.Where(h => h.SessionKey != excludeSessionKey);

        return await query.AnyAsync(ct);
    }

    public async Task DeleteExpiredAsync(CancellationToken ct = default)
    {
        var expired = await Db.TemporaryHolds
            .Where(h => h.ExpiresAt < DateTime.UtcNow)
            .ToListAsync(ct);

        if (expired.Count > 0)
        {
            Db.TemporaryHolds.RemoveRange(expired);
            await Db.SaveChangesAsync(ct);
        }
    }
}
