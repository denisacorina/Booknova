using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Bookings.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Booknova.Application.Bookings.EventHandlers;

public sealed class BookingCancelledHandler(
    IClientRepository clients,
    IBookingRepository bookings,
    IServiceRepository services,
    IBookingNotificationService notifications,
    IBookingHubNotifier hubNotifier,
    ILogger<BookingCancelledHandler> logger)
    : INotificationHandler<BookingCancelled>
{
    public async Task Handle(BookingCancelled evt, CancellationToken ct)
    {
        var client  = await clients.GetByIdAsync(evt.ClientId, ct);
        var booking = await bookings.GetByIdAsync(evt.BookingId, ct);

        if (client?.Email is null || booking is null)
        {
            logger.LogWarning("BookingCancelled {Id}: missing client email or booking", evt.BookingId);
            return;
        }

        var serviceId   = booking.Slots.FirstOrDefault()?.ServiceId;
        var service     = serviceId.HasValue ? await services.GetByIdAsync(serviceId.Value, ct) : null;

        await notifications.SendBookingCancelledAsync(new BookingCancelledNotification(
            ClientEmail:  client.Email.Value,
            ClientName:   client.FullName,
            ServiceName:  service?.Name ?? "Appointment",
            StartsAt:     evt.TimeSlot.Start,
            Reason:       string.IsNullOrWhiteSpace(evt.Reason) ? null : evt.Reason), ct);

        await hubNotifier.BookingCancelledAsync(evt.TenantId, evt.BookingId, ct);
    }
}
