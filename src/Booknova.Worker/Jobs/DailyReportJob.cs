using Booknova.Application.Common.Interfaces;
using Booknova.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Booknova.Worker.Jobs;

public class DailyReportJob(
    AppDbContext db,
    IReportNotificationService notifications,
    IConfiguration config,
    ILogger<DailyReportJob> logger)
{
    // Runs daily at 23:55 UTC — reports on yesterday's activity
    public async Task RunAsync(CancellationToken ct = default)
    {
        // Run at 23:55 — report on the calendar day that is about to end (yesterday from next midnight)
        // Use "yesterday" so the report covers a fully elapsed day when triggered at 23:55
        var yesterday      = DateTime.UtcNow.Date.AddDays(-1);
        var yesterdayEnd   = yesterday.AddDays(1); // exclusive upper bound

        // ── Bookings ─────────────────────────────────────────────────────────

        var totalCreated = await db.Bookings
            .IgnoreQueryFilters()
            .CountAsync(b => b.CreatedAt >= yesterday && b.CreatedAt < yesterdayEnd, ct);

        var totalCompleted = await db.Bookings
            .IgnoreQueryFilters()
            .CountAsync(b => b.TimeSlot.Start >= yesterday
                          && b.TimeSlot.Start < yesterdayEnd
                          && b.Status == Domain.Bookings.Enums.BookingStatus.Completed, ct);

        var totalCancelled = await db.Bookings
            .IgnoreQueryFilters()
            .CountAsync(b => b.TimeSlot.Start >= yesterday
                          && b.TimeSlot.Start < yesterdayEnd
                          && b.Status == Domain.Bookings.Enums.BookingStatus.Cancelled, ct);

        var totalNoShows = await db.Bookings
            .IgnoreQueryFilters()
            .CountAsync(b => b.TimeSlot.Start >= yesterday
                          && b.TimeSlot.Start < yesterdayEnd
                          && b.Status == Domain.Bookings.Enums.BookingStatus.NoShow, ct);

        // ── Revenue ───────────────────────────────────────────────────────────

        var revenueYesterday = await db.Bookings
            .IgnoreQueryFilters()
            .Where(b => b.TimeSlot.Start >= yesterday
                     && b.TimeSlot.Start < yesterdayEnd
                     && b.Status == Domain.Bookings.Enums.BookingStatus.Completed)
            .SumAsync(b => (decimal?)b.TotalPrice.Amount, ct) ?? 0m;

        // ── New clients ───────────────────────────────────────────────────────

        var newClients = await db.Clients
            .IgnoreQueryFilters()
            .CountAsync(c => c.CreatedAt >= yesterday && c.CreatedAt < yesterdayEnd, ct);

        // ── Structured log ────────────────────────────────────────────────────

        logger.LogInformation(
            "DAILY REPORT [{Date:yyyy-MM-dd}] " +
            "Created: {Created}, Completed: {Completed}, Cancelled: {Cancelled}, " +
            "NoShows: {NoShows}, Revenue: {Revenue:N2}, NewClients: {NewClients}",
            yesterday,
            totalCreated,
            totalCompleted,
            totalCancelled,
            totalNoShows,
            revenueYesterday,
            newClients);

        // ── Optional report email ─────────────────────────────────────────────

        var reportEmail = config["Reports:DailyRecipientEmail"];
        if (!string.IsNullOrWhiteSpace(reportEmail))
        {
            await notifications.SendDailyReportAsync(new DailyReportNotification(
                RecipientEmail: reportEmail,
                Date:           DateOnly.FromDateTime(yesterday),
                TotalBookings:  totalCreated,
                Completed:      totalCompleted,
                Cancelled:      totalCancelled,
                NoShows:        totalNoShows,
                RevenueTotal:   revenueYesterday), ct);

            logger.LogInformation(
                "DAILY REPORT: summary email dispatched to {Recipient}", reportEmail);
        }
    }
}
