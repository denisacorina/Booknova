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
    // Runs daily at 23:55 UTC
    public async Task RunAsync(CancellationToken ct = default)
    {
        var today    = DateTime.UtcNow.Date;
        var tomorrow = today.AddDays(1);

        var totalToday = await db.Bookings
            .CountAsync(b => b.TimeSlot.Start >= today && b.TimeSlot.Start < tomorrow, ct);

        var completedToday = await db.Bookings
            .CountAsync(b => b.TimeSlot.Start >= today && b.TimeSlot.Start < tomorrow
                          && b.Status == Domain.Bookings.Enums.BookingStatus.Completed, ct);

        var cancelledToday = await db.Bookings
            .CountAsync(b => b.TimeSlot.Start >= today && b.TimeSlot.Start < tomorrow
                          && b.Status == Domain.Bookings.Enums.BookingStatus.Cancelled, ct);

        var noShowToday = await db.Bookings
            .CountAsync(b => b.TimeSlot.Start >= today && b.TimeSlot.Start < tomorrow
                          && b.Status == Domain.Bookings.Enums.BookingStatus.NoShow, ct);

        // Sum revenue from completed bookings
        var revenue = await db.Bookings
            .Where(b => b.TimeSlot.Start >= today && b.TimeSlot.Start < tomorrow
                     && b.Status == Domain.Bookings.Enums.BookingStatus.Completed)
            .SumAsync(b => b.TotalPrice.Amount, ct);

        logger.LogInformation(
            "DAILY REPORT [{Date:yyyy-MM-dd}] Total: {Total}, Completed: {Completed}, " +
            "Cancelled: {Cancelled}, NoShow: {NoShow}, Revenue: ${Revenue:N2}",
            today, totalToday, completedToday, cancelledToday, noShowToday, revenue);

        var reportEmail = config["Reports:DailyRecipientEmail"];
        if (!string.IsNullOrWhiteSpace(reportEmail))
        {
            await notifications.SendDailyReportAsync(new DailyReportNotification(
                RecipientEmail: reportEmail,
                Date: DateOnly.FromDateTime(today),
                TotalBookings: totalToday,
                Completed:     completedToday,
                Cancelled:     cancelledToday,
                NoShows:       noShowToday,
                RevenueTotal:  revenue), ct);
        }
    }
}
