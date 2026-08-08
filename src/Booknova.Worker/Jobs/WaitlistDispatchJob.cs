using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Bookings.Enums;
using Booknova.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Booknova.Worker.Jobs;

public class WaitlistDispatchJob(
    AppDbContext db,
    IBookingNotificationService notifications,
    ILogger<WaitlistDispatchJob> logger)
{
    // Runs every 5 minutes — dispatches waitlist notifications for recently freed slots
    public async Task RunAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        var cancelledSince = now.AddHours(-1);
        var today = DateOnly.FromDateTime(now);

        // Step 1: find bookings cancelled in the last hour
        var recentlyCancelled = await db.Bookings
            .IgnoreQueryFilters()
            .Where(b => b.Status == BookingStatus.Cancelled
                     && b.CancelledAt >= cancelledSince
                     && b.TimeSlot.Start >= now) // only future slots are worth waitlisting
            .ToListAsync(ct);

        if (recentlyCancelled.Count == 0)
        {
            logger.LogDebug("WaitlistDispatch: no recently cancelled future bookings found");
            return;
        }

        logger.LogInformation(
            "WaitlistDispatch: found {Count} recently cancelled booking(s) to process",
            recentlyCancelled.Count);

        var notified = 0;

        foreach (var cancelled in recentlyCancelled)
        {
            var slotDate = DateOnly.FromDateTime(cancelled.TimeSlot.Start);

            // Determine which service(s) were on this booking
            var serviceIds = await db.BookingSlots
                .IgnoreQueryFilters()
                .Where(s => s.BookingId == cancelled.Id)
                .Select(s => s.ServiceId)
                .Distinct()
                .ToListAsync(ct);

            // Find waitlist entries for the same salon + same date that are not yet notified
            // Match on serviceId when present, or fall back to salon+date only
            var waitlistQuery = db.WaitlistEntries
                .IgnoreQueryFilters()
                .Where(w => w.SalonId == cancelled.SalonId
                         && w.Date == slotDate
                         && !w.IsNotified
                         && !w.IsAccepted);

            if (serviceIds.Count > 0)
                waitlistQuery = waitlistQuery.Where(w => w.ServiceId == null || serviceIds.Contains(w.ServiceId.Value));

            var waitlistEntries = await waitlistQuery
                .OrderBy(w => w.CreatedAt) // FIFO — earliest registration gets priority
                .Take(10)
                .ToListAsync(ct);

            foreach (var entry in waitlistEntries)
            {
                var client = await db.Clients
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(c => c.Id == entry.ClientId, ct);

                var salon = await db.Salons
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(s => s.Id == entry.SalonId, ct);

                if (client?.Email is null || salon is null)
                {
                    logger.LogWarning(
                        "WaitlistDispatch: skipping entry {EntryId} — client email or salon missing",
                        entry.Id);
                    continue;
                }

                try
                {
                    await notifications.SendWaitlistSlotAvailableAsync(
                        client.Email.Value,
                        client.FullName,
                        salon.Name,
                        entry.Date,
                        ct);

                    entry.MarkNotified();
                    notified++;

                    logger.LogInformation(
                        "WaitlistDispatch: notified client {ClientId} for salon {SalonId} on {Date} (WaitlistEntryId: {EntryId})",
                        client.Id, salon.Id, entry.Date, entry.Id);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex,
                        "WaitlistDispatch: failed to notify client {ClientId} for entry {EntryId}",
                        entry.ClientId, entry.Id);
                }
            }
        }

        // Step 2: also process any unnotified waitlist entries where capacity has opened up
        // (catches cases where a cancellation happened before the job window)
        var remainingEntries = await db.WaitlistEntries
            .IgnoreQueryFilters()
            .Where(w => !w.IsNotified && !w.IsAccepted && w.Date >= today)
            .OrderBy(w => w.Date)
            .Take(100)
            .ToListAsync(ct);

        foreach (var entry in remainingEntries)
        {
            var dayStart = entry.Date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var dayEnd   = dayStart.AddDays(1);

            var activeEmployeeCount = await db.Employees
                .IgnoreQueryFilters()
                .CountAsync(e => e.SalonId == entry.SalonId && e.IsActive, ct);

            var bookedCount = await db.Bookings
                .IgnoreQueryFilters()
                .CountAsync(b => b.SalonId == entry.SalonId
                              && b.TimeSlot.Start < dayEnd
                              && b.TimeSlot.End > dayStart
                              && b.Status != BookingStatus.Cancelled, ct);

            // Heuristic: 12 bookings per employee per day as the day capacity ceiling
            if (activeEmployeeCount <= 0 || bookedCount >= activeEmployeeCount * 12)
                continue;

            var client = await db.Clients
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.Id == entry.ClientId, ct);

            var salon = await db.Salons
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.Id == entry.SalonId, ct);

            if (client?.Email is null || salon is null)
                continue;

            try
            {
                await notifications.SendWaitlistSlotAvailableAsync(
                    client.Email.Value,
                    client.FullName,
                    salon.Name,
                    entry.Date,
                    ct);

                entry.MarkNotified();
                notified++;

                logger.LogInformation(
                    "WaitlistDispatch: capacity-based notification sent for entry {EntryId}", entry.Id);
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "WaitlistDispatch: failed capacity-based notification for entry {EntryId}", entry.Id);
            }
        }

        await db.SaveChangesAsync(ct);

        logger.LogInformation("WaitlistDispatch: run complete — {Notified} waitlist notification(s) sent", notified);
    }
}
