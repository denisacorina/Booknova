using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Bookings.Enums;
using Booknova.Domain.Notifications;
using Booknova.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Booknova.Worker.Jobs;

public class RetentionAutomationJob(
    AppDbContext db,
    IBookingNotificationService notifications,
    ILogger<RetentionAutomationJob> logger)
{
    // Runs daily — sends re-engagement emails and birthday greetings
    public async Task RunAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        var retentionSent = await RunRetentionAsync(now, ct);
        var birthdaySent  = await RunBirthdayAsync(now, ct);

        logger.LogInformation(
            "RetentionAutomation complete — RetentionEmailsSent: {Retention}, BirthdayGreetingsSent: {Birthday}",
            retentionSent, birthdaySent);
    }

    private async Task<int> RunRetentionAsync(DateTime now, CancellationToken ct)
    {
        var thirtyDaysAgo  = now.AddDays(-30);
        var dedupeWindow   = now.AddDays(-14); // don't re-send within 14 days
        const string retentionType = "retention";

        // Clients who had a completed booking before the 30-day cutoff
        // but have had NO booking at all in the last 30 days
        var inactiveClientIds = await db.Bookings
            .IgnoreQueryFilters()
            .Where(b => b.Status == BookingStatus.Completed
                     && b.TimeSlot.End < thirtyDaysAgo)
            .Select(b => b.ClientId)
            .Distinct()
            .Except(
                db.Bookings
                    .IgnoreQueryFilters()
                    .Where(b => b.TimeSlot.End >= thirtyDaysAgo)
                    .Select(b => b.ClientId)
                    .Distinct())
            .Take(500)
            .ToListAsync(ct);

        if (inactiveClientIds.Count == 0)
        {
            logger.LogDebug("RetentionAutomation: no inactive clients found");
            return 0;
        }

        // Clients who already received a retention notification in the last 14 days — skip them
        var recentlyNotifiedClientIds = await db.Notifications
            .IgnoreQueryFilters()
            .Where(n => n.Type == retentionType
                     && n.CreatedAt >= dedupeWindow
                     && inactiveClientIds.Contains(n.ClientId))
            .Select(n => n.ClientId)
            .Distinct()
            .ToListAsync(ct);

        var eligibleClientIds = inactiveClientIds
            .Except(recentlyNotifiedClientIds)
            .ToList();

        logger.LogInformation(
            "RetentionAutomation: {Inactive} inactive client(s), {Excluded} recently notified, {Eligible} eligible",
            inactiveClientIds.Count, recentlyNotifiedClientIds.Count, eligibleClientIds.Count);

        var sent = 0;

        foreach (var clientId in eligibleClientIds)
        {
            var client = await db.Clients
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.Id == clientId, ct);

            if (client is null || client.IsBlacklisted || client.Email is null)
                continue;

            var lastVisit = await db.Bookings
                .IgnoreQueryFilters()
                .Where(b => b.ClientId == clientId && b.Status == BookingStatus.Completed)
                .MaxAsync(b => (DateTime?)b.TimeSlot.End, ct);

            if (lastVisit is null)
                continue;

            try
            {
                await notifications.SendRetentionRebookAsync(
                    client.Email.Value,
                    client.FullName,
                    lastVisit.Value,
                    ct);

                // Record notification so future runs don't re-send within the dedupe window
                db.Notifications.Add(new Notification(
                    client.TenantId,
                    client.Id,
                    retentionType,
                    "We miss you!",
                    $"It's been a while since your last visit on {lastVisit.Value:MMMM d, yyyy}. Book again today."));

                sent++;

                logger.LogInformation(
                    "RetentionAutomation: retention email sent — ClientId: {ClientId}, LastVisit: {LastVisit:yyyy-MM-dd}",
                    clientId, lastVisit.Value);
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "RetentionAutomation: failed to send retention email to client {ClientId}", clientId);
            }
        }

        if (sent > 0)
            await db.SaveChangesAsync(ct);

        return sent;
    }

    private async Task<int> RunBirthdayAsync(DateTime now, CancellationToken ct)
    {
        var dedupeWindow = now.AddDays(-14);
        const string birthdayType = "birthday";

        // Load clients with a known birthday; filter by month+day in-memory
        // (pushing DateOnly month/day range comparisons through EF is fragile across providers)
        var allClientsWithBirthday = await db.Clients
            .IgnoreQueryFilters()
            .Where(c => c.DateOfBirth != null && !c.IsBlacklisted && c.Email != null)
            .Select(c => new
            {
                c.Id,
                c.TenantId,
                c.DateOfBirth,
                c.FullName,
                Email = c.Email!.Value
            })
            .Take(5000)
            .ToListAsync(ct);

        var todayDate  = DateOnly.FromDateTime(now);
        var windowEnd  = todayDate.AddDays(7);

        // Birthday falls within today..today+7 (using this year's occurrence)
        var birthdayCandidates = allClientsWithBirthday
            .Where(c =>
            {
                var bday = c.DateOfBirth!.Value;
                var thisYearBirthday = new DateOnly(now.Year, bday.Month, bday.Day);
                return thisYearBirthday >= todayDate && thisYearBirthday <= windowEnd;
            })
            .ToList();

        if (birthdayCandidates.Count == 0)
        {
            logger.LogDebug("RetentionAutomation: no birthday clients in the next 7 days");
            return 0;
        }

        var candidateIds = birthdayCandidates.Select(c => c.Id).ToList();

        // Exclude clients who already got a birthday notification in the last 14 days
        var recentlyGreeted = await db.Notifications
            .IgnoreQueryFilters()
            .Where(n => n.Type == birthdayType
                     && n.CreatedAt >= dedupeWindow
                     && candidateIds.Contains(n.ClientId))
            .Select(n => n.ClientId)
            .Distinct()
            .ToListAsync(ct);

        var eligibleBirthdays = birthdayCandidates
            .Where(c => !recentlyGreeted.Contains(c.Id))
            .ToList();

        var sent = 0;

        foreach (var candidate in eligibleBirthdays)
        {
            try
            {
                // No dedicated birthday method on the interface; SendRetentionRebookAsync
                // is the closest re-engagement channel available
                await notifications.SendRetentionRebookAsync(
                    candidate.Email,
                    candidate.FullName,
                    now,
                    ct);

                db.Notifications.Add(new Notification(
                    candidate.TenantId,
                    candidate.Id,
                    birthdayType,
                    "Happy Birthday!",
                    $"Wishing {candidate.FullName} a wonderful birthday — enjoy a special offer this week."));

                sent++;

                logger.LogInformation(
                    "RetentionAutomation: birthday greeting sent — ClientId: {ClientId}, Birthday: {Birthday}",
                    candidate.Id, candidate.DateOfBirth);
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "RetentionAutomation: failed to send birthday greeting to client {ClientId}", candidate.Id);
            }
        }

        if (sent > 0)
            await db.SaveChangesAsync(ct);

        return sent;
    }
}
