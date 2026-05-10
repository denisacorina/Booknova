namespace Booknova.Application.Common.Interfaces;

public interface IBookingNotificationService
{
    Task SendBookingConfirmedAsync(BookingConfirmedNotification notification, CancellationToken ct = default);
    Task SendBookingCancelledAsync(BookingCancelledNotification notification, CancellationToken ct = default);
    Task SendBookingReminderAsync(BookingReminderNotification notification, CancellationToken ct = default);
    Task SendBookingRescheduledAsync(BookingRescheduledNotification notification, CancellationToken ct = default);
}
