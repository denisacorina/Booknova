using System.Data;
using System.Text.Json;
using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Notifications;
using Booknova.Infrastructure.Persistence;
using Booknova.Infrastructure.Persistence.Integration;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Api.Endpoints;

public static class BookingIntegrationEventEndpoints
{
    public static WebApplication MapBookingIntegrationEventEndpoints(this WebApplication app)
    {
        app.MapPost("/internal/booking-events", async (
            HttpContext context,
            AppDbContext db,
            IBookingHubNotifier hubNotifier,
            IBookingNotificationService bookingNotifications,
            IConfiguration configuration,
            CancellationToken cancellationToken) =>
        {
            var expectedKey = configuration["InternalApi:Key"];
            var suppliedKey = context.Request.Headers["X-Booknova-Internal-Key"].FirstOrDefault();
            if (string.IsNullOrWhiteSpace(expectedKey) || !string.Equals(expectedKey, suppliedKey, StringComparison.Ordinal))
                return Results.Unauthorized();

            using var document = await JsonDocument.ParseAsync(context.Request.Body, cancellationToken: cancellationToken);
            var root = document.RootElement;
            var eventId = root.GetProperty("eventId").GetGuid();
            var eventType = root.GetProperty("eventType").GetString() ?? string.Empty;
            var data = root.GetProperty("data");
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            if (await db.ProcessedIntegrationEvents.AnyAsync(item => item.EventId == eventId, cancellationToken))
                return Results.NoContent();
            Guid? hubTenantId = null;
            Guid? hubBookingId = null;
            Guid? hubSalonId = null;
            string? hubStatus = null;

            switch (eventType)
            {
                case "booking.notification-requested":
                    db.Notifications.Add(new Notification(
                        data.GetProperty("tenantId").GetGuid(),
                        data.GetProperty("clientId").GetGuid(),
                        "booking",
                        data.GetProperty("subject").GetString() ?? "Booking update",
                        data.GetProperty("message").GetString() ?? string.Empty));
                    await SendBookingNotificationAsync(bookingNotifications, data, cancellationToken);
                    break;
                case "client.booking-note-requested":
                {
                    var tenantId = data.GetProperty("tenantId").GetGuid();
                    var clientId = data.GetProperty("clientId").GetGuid();
                    var client = await db.Clients.IgnoreQueryFilters().SingleOrDefaultAsync(
                        item => item.TenantId == tenantId && item.Id == clientId, cancellationToken);
                    client?.AddNote(data.GetProperty("authorUserId").GetGuid(), data.GetProperty("note").GetString() ?? string.Empty);
                    break;
                }
                case "client.no-show-recording-requested":
                {
                    var tenantId = data.GetProperty("tenantId").GetGuid();
                    var clientId = data.GetProperty("clientId").GetGuid();
                    var client = await db.Clients.IgnoreQueryFilters().SingleOrDefaultAsync(
                        item => item.TenantId == tenantId && item.Id == clientId, cancellationToken);
                    client?.RecordNoShow();
                    break;
                }
                case "client-package.booking-action":
                {
                    var tenantId = data.GetProperty("tenantId").GetGuid();
                    var packageId = data.GetProperty("packageId").GetGuid();
                    var bookingId = data.GetProperty("bookingId").GetGuid();
                    var package = await db.ClientPackages.IgnoreQueryFilters().Include(item => item.Reservations)
                        .SingleOrDefaultAsync(item => item.TenantId == tenantId && item.Id == packageId, cancellationToken);
                    if (package is not null)
                    {
                        switch (data.GetProperty("action").GetString())
                        {
                            case "Reserve": package.ReserveSession(
                                bookingId,
                                DateOnly.Parse(data.GetProperty("bookingDate").GetString()!, System.Globalization.CultureInfo.InvariantCulture)); break;
                            case "Release": package.ReleaseReservation(bookingId); break;
                            case "Consume" when package.HasReservationForBooking(bookingId): package.ConsumeReservation(bookingId); break;
                        }
                    }
                    break;
                }
                case "booking.created":
                    hubTenantId = data.GetProperty("tenantId").GetGuid();
                    hubBookingId = data.GetProperty("bookingId").GetGuid();
                    break;
                case "booking.cancelled":
                    hubTenantId = data.GetProperty("tenantId").GetGuid();
                    hubBookingId = data.GetProperty("bookingId").GetGuid();
                    hubSalonId = data.GetProperty("salonId").GetGuid();
                    break;
                case "booking.rescheduled":
                    hubTenantId = data.GetProperty("tenantId").GetGuid();
                    hubBookingId = data.GetProperty("bookingId").GetGuid();
                    break;
                case "booking.status-changed":
                    hubTenantId = data.GetProperty("tenantId").GetGuid();
                    hubBookingId = data.GetProperty("bookingId").GetGuid();
                    hubStatus = data.GetProperty("status").GetString();
                    break;
            }

            db.ProcessedIntegrationEvents.Add(new ProcessedIntegrationEvent
            {
                EventId = eventId,
                EventType = eventType,
                ProcessedAtUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            if (hubTenantId.HasValue && hubBookingId.HasValue)
            {
                if (eventType == "booking.created") await hubNotifier.BookingCreatedAsync(hubTenantId.Value, hubBookingId.Value, cancellationToken);
                else if (eventType == "booking.cancelled") await hubNotifier.BookingCancelledAsync(hubTenantId.Value, hubBookingId.Value, cancellationToken);
                else if (eventType == "booking.rescheduled") await hubNotifier.BookingRescheduledAsync(hubTenantId.Value, hubBookingId.Value, cancellationToken);
                else if (hubStatus is not null) await hubNotifier.BookingStatusChangedAsync(hubTenantId.Value, hubBookingId.Value, hubStatus, cancellationToken);
                if (hubSalonId.HasValue) await hubNotifier.QueueUpdatedAsync(hubTenantId.Value, hubSalonId.Value, cancellationToken);
            }

            return Results.NoContent();
        }).AllowAnonymous();

        return app;
    }

    private static async Task SendBookingNotificationAsync(
        IBookingNotificationService notifications,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var email = OptionalString(data, "clientEmail");
        if (string.IsNullOrWhiteSpace(email))
            return;

        var template = data.GetProperty("template").GetString();
        var clientName = OptionalString(data, "clientName") ?? "Client";
        var serviceName = OptionalString(data, "serviceName") ?? "Appointment";
        var employeeName = OptionalString(data, "employeeName") ?? "Team member";
        var salonName = OptionalString(data, "salonName") ?? "Your salon";
        var startsAt = data.GetProperty("startsAtUtc").GetDateTimeOffset().UtcDateTime;

        switch (template)
        {
            case "booking-confirmed":
                await notifications.SendBookingConfirmedAsync(new BookingConfirmedNotification(
                    email, clientName, serviceName, employeeName, salonName, startsAt), cancellationToken);
                break;
            case "booking-cancelled":
                await notifications.SendBookingCancelledAsync(new BookingCancelledNotification(
                    email, clientName, serviceName, startsAt, OptionalString(data, "reason")), cancellationToken);
                break;
            case "booking-rescheduled":
                var previousStartsAt = data.GetProperty("previousStartsAtUtc").GetDateTimeOffset().UtcDateTime;
                await notifications.SendBookingRescheduledAsync(new BookingRescheduledNotification(
                    email, clientName, serviceName, employeeName, salonName, previousStartsAt, startsAt), cancellationToken);
                break;
            case "booking-reminder":
                var window = OptionalString(data, "reminderWindow") == "1h"
                    ? ReminderWindow.OneHour
                    : ReminderWindow.TwentyFourHours;
                await notifications.SendBookingReminderAsync(new BookingReminderNotification(
                    email, clientName, serviceName, employeeName, salonName, startsAt, window), cancellationToken);
                break;
        }
    }

    private static string? OptionalString(JsonElement element, string propertyName) =>
        element.TryGetProperty(propertyName, out var property) && property.ValueKind != JsonValueKind.Null
            ? property.GetString()
            : null;
}
