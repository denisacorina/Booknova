using Booknova.BookingService.Application;
using Booknova.BookingService.Domain;
using Booknova.BookingService.Persistence;
using Booknova.SharedContracts.Bookings;
using Microsoft.EntityFrameworkCore;

namespace Booknova.BookingService.Integration;

public sealed class BookingAutomationWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<BookingAutomationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue("BookingAutomation:Enabled", true))
            return;

        var interval = TimeSpan.FromSeconds(Math.Max(30, configuration.GetValue("BookingAutomation:IntervalSeconds", 300)));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(exception, "Booking automation cycle failed");
            }

            await Task.Delay(interval, stoppingToken);
        }
    }

    public async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
        var outbox = scope.ServiceProvider.GetRequiredService<OutboxWriter>();
        var now = DateTime.UtcNow;

        await db.TemporaryHolds.Where(item => item.ExpiresAtUtc <= now).ExecuteDeleteAsync(cancellationToken);
        await MarkNoShowsAsync(db, outbox, now.AddMinutes(-30), cancellationToken);
        await QueueRemindersAsync(db, outbox, now, now.AddHours(24), "24h", cancellationToken);
        await QueueRemindersAsync(db, outbox, now, now.AddHours(1), "1h", cancellationToken);
    }

    private static async Task MarkNoShowsAsync(
        BookingDbContext db,
        OutboxWriter outbox,
        DateTime cutoff,
        CancellationToken cancellationToken)
    {
        var bookings = await db.Bookings.Include(item => item.Slots)
            .Where(item => item.Status == BookingStatus.Confirmed && item.EndsAtUtc < cutoff)
            .ToListAsync(cancellationToken);

        foreach (var booking in bookings)
        {
            booking.MarkNoShow();
            if (booking.ClientPackageId.HasValue)
            {
                var reservation = await db.PackageReservations.FirstOrDefaultAsync(item =>
                    item.TenantId == booking.TenantId && item.BookingId == booking.Id &&
                    item.Status == PackageReservationStatus.Reserved, cancellationToken);
                if (reservation is not null)
                {
                    reservation.Consume();
                    var package = await db.ClientPackages.FirstOrDefaultAsync(item =>
                        item.TenantId == booking.TenantId && item.Id == booking.ClientPackageId.Value, cancellationToken);
                    if (package is not null)
                    {
                        package.ReservedSessions = Math.Max(0, package.ReservedSessions - 1);
                        package.ConsumedSessions++;
                    }
                    outbox.Add(booking.TenantId, "client-package.booking-action", 1,
                        new ClientPackageBookingActionV1(booking.Id, booking.TenantId, booking.ClientPackageId.Value,
                            DateOnly.FromDateTime(booking.StartsAtUtc), "Consume"));
                }
            }

            outbox.Add(booking.TenantId, "booking.status-changed", 1,
                new BookingStatusChangedV1(booking.Id, booking.TenantId, booking.SalonId, booking.ClientId, "NoShow"));
            outbox.Add(booking.TenantId, "client.no-show-recording-requested", 1,
                new BookingStatusChangedV1(booking.Id, booking.TenantId, booking.SalonId, booking.ClientId, "NoShow"));
        }

        if (bookings.Count > 0)
            await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task QueueRemindersAsync(
        BookingDbContext db,
        OutboxWriter outbox,
        DateTime now,
        DateTime target,
        string window,
        CancellationToken cancellationToken)
    {
        var from = target.AddMinutes(-5);
        var to = target.AddMinutes(5);
        var kind = $"reminder-{window}";
        var bookings = await db.Bookings.Include(item => item.Slots)
            .Where(item => item.Status == BookingStatus.Confirmed && item.StartsAtUtc >= from && item.StartsAtUtc <= to &&
                !db.BookingAutomationMarkers.Any(marker => marker.BookingId == item.Id && marker.Kind == kind))
            .ToListAsync(cancellationToken);

        foreach (var booking in bookings)
        {
            var client = await db.Clients.AsNoTracking().FirstOrDefaultAsync(item => item.TenantId == booking.TenantId && item.Id == booking.ClientId, cancellationToken);
            if (client?.Email is null)
                continue;
            var employee = await db.Employees.AsNoTracking().FirstOrDefaultAsync(item => item.TenantId == booking.TenantId && item.Id == booking.EmployeeId, cancellationToken);
            var salon = await db.Salons.AsNoTracking().FirstOrDefaultAsync(item => item.TenantId == booking.TenantId && item.Id == booking.SalonId, cancellationToken);
            var serviceId = booking.Slots.FirstOrDefault()?.ServiceId;
            var service = serviceId.HasValue
                ? await db.Services.AsNoTracking().FirstOrDefaultAsync(item => item.TenantId == booking.TenantId && item.Id == serviceId.Value, cancellationToken)
                : null;

            db.BookingAutomationMarkers.Add(new BookingAutomationMarker
            {
                Id = Guid.NewGuid(),
                TenantId = booking.TenantId,
                BookingId = booking.Id,
                Kind = kind,
                CreatedAtUtc = now
            });
            outbox.Add(booking.TenantId, "booking.notification-requested", 1, new BookingNotificationRequestedV1(
                booking.Id, booking.TenantId, booking.ClientId, "booking-reminder", "Appointment reminder",
                $"Reminder: your appointment starts at {booking.StartsAtUtc:ddd, d MMM yyyy HH:mm}.",
                client.Email, client.FullName, service?.Name ?? "Appointment", employee?.FullName ?? "Team member",
                salon?.Name ?? "Your salon", booking.StartsAtUtc, ReminderWindow: window));
        }

        if (bookings.Count > 0)
            await db.SaveChangesAsync(cancellationToken);
    }
}
