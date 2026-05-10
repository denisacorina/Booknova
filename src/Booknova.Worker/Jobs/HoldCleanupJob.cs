using Booknova.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Booknova.Worker.Jobs;

public class HoldCleanupJob(AppDbContext db, ILogger<HoldCleanupJob> logger)
{
    // Runs every 5 minutes — deletes TemporaryHolds past their 10-min TTL
    public async Task RunAsync(CancellationToken ct = default)
    {
        var expired = await db.TemporaryHolds
            .Where(h => h.ExpiresAt < DateTime.UtcNow)
            .ToListAsync(ct);

        if (expired.Count == 0) return;

        db.TemporaryHolds.RemoveRange(expired);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Cleaned up {Count} expired TemporaryHold(s)", expired.Count);
    }
}
