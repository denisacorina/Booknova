using Booknova.Domain.Bookings.Enums;
using Booknova.Domain.Notifications;
using Booknova.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Api.Services;

public interface IBookingReminderScheduler
{
    Task<int> RunOnceAsync(CancellationToken ct = default);
}

public sealed class BookingReminderSchedulerService(
    IServiceScopeFactory scopeFactory,
    ILogger<BookingReminderSchedulerService> logger) : BackgroundService, IBookingReminderScheduler
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan TwentyFourHourTarget = TimeSpan.FromHours(24);
    private static readonly TimeSpan TwoHourTarget = TimeSpan.FromHours(2);
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(15);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TickInterval);
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Reminder scheduler tick failed.");
            }

            try
            {
                await timer.WaitForNextTickAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    public async Task<int> RunOnceAsync(CancellationToken ct = default)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = DateTime.UtcNow;
        var maxLookahead = now.AddHours(25);

        var candidates = await db.Bookings
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(b =>
                (b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.Pending)
                && b.TimeSlot.Start >= now
                && b.TimeSlot.Start <= maxLookahead)
            .Select(b => new
            {
                b.Id,
                b.ClientId,
                b.TenantId,
                StartsAt = b.TimeSlot.Start
            })
            .ToListAsync(ct);

        if (candidates.Count == 0) return 0;

        var toInsert = new List<Notification>();

        foreach (var booking in candidates)
        {
            var until = booking.StartsAt - now;
            var reminderKind = GetReminderKind(until);
            if (reminderKind is null) continue;

            var marker = $"[booking:{booking.Id}][kind:{reminderKind}]";

            var exists = await db.Notifications
                .IgnoreQueryFilters()
                .AsNoTracking()
                .AnyAsync(n =>
                    n.ClientId == booking.ClientId
                    && n.Type == "reminder"
                    && n.Body.Contains(marker), ct);
            if (exists) continue;

            var title = reminderKind == "24h"
                ? "Appointment reminder: tomorrow"
                : "Appointment reminder: soon";
            var body = reminderKind == "24h"
                ? $"Your booking starts in about 24 hours. {marker}"
                : $"Your booking starts in about 2 hours. {marker}";

            toInsert.Add(new Notification(booking.TenantId, booking.ClientId, "reminder", title, body));
        }

        if (toInsert.Count == 0) return 0;

        db.Notifications.AddRange(toInsert);
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Reminder scheduler created {Count} reminders.", toInsert.Count);
        return toInsert.Count;
    }

    private static string? GetReminderKind(TimeSpan until)
    {
        var delta24 = Abs(until - TwentyFourHourTarget);
        if (delta24 <= Window) return "24h";

        var delta2 = Abs(until - TwoHourTarget);
        if (delta2 <= Window) return "2h";

        return null;
    }

    private static TimeSpan Abs(TimeSpan value) => value < TimeSpan.Zero ? -value : value;
}
