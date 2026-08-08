using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Bookings.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Booknova.Application.Bookings.EventHandlers;

public sealed class BookingRescheduledHandler(
    IClientRepository clients,
    IEmployeeRepository employees,
    IBookingRepository bookings,
    IServiceRepository services,
    ISalonRepository salons,
    IBookingNotificationService notifications,
    IBookingHubNotifier hubNotifier,
    ILogger<BookingRescheduledHandler> logger)
    : INotificationHandler<BookingRescheduled>
{
    public async Task Handle(BookingRescheduled evt, CancellationToken ct)
    {
        var booking  = await bookings.GetByIdAsync(evt.BookingId, ct);
        var client   = booking is not null ? await clients.GetByIdAsync(booking.ClientId, ct) : null;
        var employee = booking is not null ? await employees.GetByIdAsync(booking.EmployeeId, ct) : null;

        if (client?.Email is null || employee is null || booking is null)
        {
            logger.LogWarning(
                "BookingRescheduled {Id}: missing data — client email: {HasEmail}, employee: {HasEmployee}",
                evt.BookingId, client?.Email is not null, employee is not null);
            await hubNotifier.BookingRescheduledAsync(evt.TenantId, evt.BookingId, ct);
            return;
        }

        var serviceId = booking.Slots.FirstOrDefault()?.ServiceId;
        var service   = serviceId.HasValue ? await services.GetByIdAsync(serviceId.Value, ct) : null;
        var salon     = await salons.GetByIdAsync(booking.SalonId, ct);

        await notifications.SendBookingRescheduledAsync(new BookingRescheduledNotification(
            ClientEmail:  client.Email.Value,
            ClientName:   client.FullName,
            ServiceName:  service?.Name ?? "Appointment",
            EmployeeName: employee.FullName,
            SalonName:    salon?.Name ?? "Your salon",
            OldStartsAt:  evt.OldTimeSlot.Start,
            NewStartsAt:  evt.NewTimeSlot.Start), ct);

        await hubNotifier.BookingRescheduledAsync(evt.TenantId, evt.BookingId, ct);
    }
}
