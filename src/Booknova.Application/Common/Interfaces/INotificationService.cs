namespace Booknova.Application.Common.Interfaces;

// Notification payload records shared by IBookingNotificationService and IReportNotificationService

public record BookingConfirmedNotification(
    string ClientEmail,
    string ClientName,
    string ServiceName,
    string EmployeeName,
    string SalonName,
    DateTime StartsAt);

public record BookingCancelledNotification(
    string ClientEmail,
    string ClientName,
    string ServiceName,
    DateTime StartsAt,
    string? Reason);

public record BookingReminderNotification(
    string ClientEmail,
    string ClientName,
    string ServiceName,
    string EmployeeName,
    string SalonName,
    DateTime StartsAt,
    ReminderWindow Window);

public record BookingRescheduledNotification(
    string ClientEmail,
    string ClientName,
    string ServiceName,
    string EmployeeName,
    string SalonName,
    DateTime OldStartsAt,
    DateTime NewStartsAt);

public record DailyReportNotification(
    string RecipientEmail,
    DateOnly Date,
    int TotalBookings,
    int Completed,
    int Cancelled,
    int NoShows,
    decimal RevenueTotal);

public enum ReminderWindow { TwentyFourHours, OneHour }
