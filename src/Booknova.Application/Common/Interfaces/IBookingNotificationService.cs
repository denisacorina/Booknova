namespace Booknova.Application.Common.Interfaces;

public interface IBookingNotificationService
{
    Task SendBookingConfirmedAsync(BookingConfirmedNotification notification, CancellationToken ct = default);
    Task SendBookingCancelledAsync(BookingCancelledNotification notification, CancellationToken ct = default);
    Task SendBookingRescheduledAsync(BookingRescheduledNotification notification, CancellationToken ct = default);
    Task SendBookingReminderAsync(BookingReminderNotification notification, CancellationToken ct = default);
    Task SendPasswordResetAsync(string email, string resetLink, CancellationToken ct = default);
    Task SendWaitlistSlotAvailableAsync(string email, string clientName, string salonName, DateOnly date, CancellationToken ct = default);
    Task SendRetentionRebookAsync(string email, string clientName, DateTime lastVisitAt, CancellationToken ct = default);
}
