using Booknova.Application.Common.Interfaces;
using Microsoft.Extensions.Logging;

namespace Booknova.Worker.Jobs;

public class BookingReminderJob(
    IBookingJobRepository bookings,
    IClientRepository clients,
    IEmployeeRepository employees,
    IServiceRepository services,
    ISalonRepository salons,
    IBookingNotificationService notifications,
    ILogger<BookingReminderJob> logger)
{
    // Runs every 5 minutes — sends 24h and 1h reminders
    public async Task RunAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        var window24hFrom = now.AddHours(23).AddMinutes(55);
        var window24hTo   = now.AddHours(24).AddMinutes(5);
        var window1hFrom  = now.AddMinutes(55);
        var window1hTo    = now.AddMinutes(65);

        var upcoming24h = await bookings.GetUpcomingInWindowAsync(window24hFrom, window24hTo, ct);
        var upcoming1h  = await bookings.GetUpcomingInWindowAsync(window1hFrom,  window1hTo,  ct);

        logger.LogInformation("Reminders: {Count24h} × 24h, {Count1h} × 1h",
            upcoming24h.Count, upcoming1h.Count);

        await SendRemindersAsync(upcoming24h, ReminderWindow.TwentyFourHours, ct);
        await SendRemindersAsync(upcoming1h,  ReminderWindow.OneHour,         ct);
    }

    private async Task SendRemindersAsync(
        IList<Domain.Bookings.Booking> upcomingBookings,
        ReminderWindow window,
        CancellationToken ct)
    {
        foreach (var booking in upcomingBookings)
        {
            try
            {
                var client   = await clients.GetByIdAsync(booking.ClientId, ct);
                var employee = await employees.GetByIdAsync(booking.EmployeeId, ct);
                var salon    = await salons.GetByIdAsync(booking.SalonId, ct);

                var serviceId = booking.Slots.FirstOrDefault()?.ServiceId;
                var service   = serviceId.HasValue
                    ? await services.GetByIdAsync(serviceId.Value, ct)
                    : null;

                if (client?.Email is null)
                {
                    logger.LogDebug(
                        "Skipping reminder for booking {Id}: client has no email", booking.Id);
                    continue;
                }

                await notifications.SendBookingReminderAsync(new BookingReminderNotification(
                    ClientEmail:  client.Email.Value,
                    ClientName:   client.FullName,
                    ServiceName:  service?.Name ?? "Appointment",
                    EmployeeName: employee?.FullName ?? "Team member",
                    SalonName:    salon?.Name ?? "Your salon",
                    StartsAt:     booking.TimeSlot.Start,
                    Window:       window), ct);

                logger.LogInformation(
                    "Reminder {Window} sent — BookingId: {Id}, Client: {Client}",
                    window, booking.Id, client.FullName);
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "Failed to send {Window} reminder for booking {Id}", window, booking.Id);
            }
        }
    }
}
