using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Bookings;
using Booknova.Domain.Bookings.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Infrastructure.Persistence.Repositories;

public class TemporaryHoldRepository(AppDbContext db) : BaseRepository<TemporaryHold>(db), ITemporaryHoldRepository
{
    public async Task<bool> HasOverlappingHoldAsync(Guid employeeId, TimeSlot timeSlot, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var holds = await Db.TemporaryHolds
            .Where(h => h.EmployeeId == employeeId && h.ExpiresAt > now)
            .ToListAsync(ct);

        return holds.Any(h => h.TimeSlot.Overlaps(timeSlot));
    }
}
