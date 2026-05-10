using System.Net;
using System.Net.Mail;
using Booknova.Application.Common.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Booknova.Infrastructure.Services;

public class EmailNotificationService(
    IConfiguration config,
    ILogger<EmailNotificationService> logger)
    : IBookingNotificationService, IReportNotificationService
{
    private SmtpSettings Settings => new(
        Host:     config["Email:Smtp:Host"]     ?? "localhost",
        Port:     int.Parse(config["Email:Smtp:Port"] ?? "587"),
        Username: config["Email:Smtp:Username"] ?? "",
        Password: config["Email:Smtp:Password"] ?? "",
        FromAddress: config["Email:FromAddress"] ?? "noreply@booknova.app",
        FromName:    config["Email:FromName"]    ?? "Booknova",
        Enabled: bool.Parse(config["Email:Enabled"] ?? "false"));

    public async Task SendBookingRescheduledAsync(BookingRescheduledNotification n, CancellationToken ct = default)
    {
        var subject = $"Booking rescheduled — {n.SalonName}";
        var body = $"""
            Hi {n.ClientName},

            Your appointment has been rescheduled:

              Service:   {n.ServiceName}
              With:      {n.EmployeeName}
              Salon:     {n.SalonName}
              New Date:  {n.NewStartsAt:dddd, MMMM d} at {n.NewStartsAt:h:mm tt}

            If you have any questions, please contact us.

            The Booknova Team
            """;

        await SendAsync(n.ClientEmail, subject, body, ct);
        logger.LogInformation("Reschedule notice sent to {Email}", n.ClientEmail);
    }

    public async Task SendBookingReminderAsync(BookingReminderNotification n, CancellationToken ct = default)
    {
        var windowLabel = n.Window == ReminderWindow.OneHour ? "1 hour" : "24 hours";
        var subject = $"Reminder: Your appointment in {windowLabel} — {n.SalonName}";
        var body = $"""
            Hi {n.ClientName},

            This is a friendly reminder that you have an appointment coming up in {windowLabel}:

              Service:   {n.ServiceName}
              With:      {n.EmployeeName}
              Salon:     {n.SalonName}
              Date/Time: {n.StartsAt:dddd, MMMM d} at {n.StartsAt:h:mm tt}

            If you need to reschedule or cancel, please contact us as soon as possible.

            See you soon!
            The Booknova Team
            """;

        await SendAsync(n.ClientEmail, subject, body, ct);
        logger.LogInformation("Reminder ({Window}) sent to {Email}", windowLabel, n.ClientEmail);
    }

    public async Task SendBookingConfirmedAsync(BookingConfirmedNotification n, CancellationToken ct = default)
    {
        var subject = $"Booking confirmed — {n.SalonName}";
        var body = $"""
            Hi {n.ClientName},

            Your appointment has been confirmed!

              Service:   {n.ServiceName}
              With:      {n.EmployeeName}
              Salon:     {n.SalonName}
              Date/Time: {n.StartsAt:dddd, MMMM d} at {n.StartsAt:h:mm tt}

            We look forward to seeing you.

            The Booknova Team
            """;

        await SendAsync(n.ClientEmail, subject, body, ct);
        logger.LogInformation("Confirmation sent to {Email}", n.ClientEmail);
    }

    public async Task SendBookingCancelledAsync(BookingCancelledNotification n, CancellationToken ct = default)
    {
        var subject = $"Booking cancelled — {n.ServiceName}";
        var body = $"""
            Hi {n.ClientName},

            Your appointment on {n.StartsAt:MMMM d} at {n.StartsAt:h:mm tt} for {n.ServiceName}
            has been cancelled.
            {(n.Reason is not null ? $"\nReason: {n.Reason}\n" : "")}
            If you'd like to rebook, please visit our booking page or contact us directly.

            The Booknova Team
            """;

        await SendAsync(n.ClientEmail, subject, body, ct);
        logger.LogInformation("Cancellation notice sent to {Email}", n.ClientEmail);
    }

    public async Task SendDailyReportAsync(DailyReportNotification n, CancellationToken ct = default)
    {
        var subject = $"Daily Report — {n.Date:MMMM d, yyyy}";
        var body = $"""
            Daily Booking Summary for {n.Date:MMMM d, yyyy}

              Total bookings:  {n.TotalBookings}
              Completed:       {n.Completed}
              Cancelled:       {n.Cancelled}
              No-shows:        {n.NoShows}
              Revenue:         ${n.RevenueTotal:N2}

            This report is generated automatically by Booknova.
            """;

        await SendAsync(n.RecipientEmail, subject, body, ct);
        logger.LogInformation("Daily report sent to {Email}", n.RecipientEmail);
    }

    private async Task SendAsync(string to, string subject, string body, CancellationToken ct)
    {
        var s = Settings;
        if (!s.Enabled)
        {
            logger.LogDebug("[EMAIL DISABLED] To: {To} | Subject: {Subject}", to, subject);
            return;
        }

        using var client = new SmtpClient(s.Host, s.Port)
        {
            Credentials = new NetworkCredential(s.Username, s.Password),
            EnableSsl = s.Port != 25,
        };

        using var message = new MailMessage
        {
            From = new MailAddress(s.FromAddress, s.FromName),
            Subject = subject,
            Body = body,
            IsBodyHtml = false,
        };
        message.To.Add(to);

        try
        {
            await client.SendMailAsync(message, ct);
        }
        catch (Exception ex)
        {
            // Log but don't throw — a failed notification must not crash the booking flow
            logger.LogError(ex, "Failed to send email to {To}: {Subject}", to, subject);
        }
    }

    private record SmtpSettings(string Host, int Port, string Username, string Password,
                                  string FromAddress, string FromName, bool Enabled);
}
