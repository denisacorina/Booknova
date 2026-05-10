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
        if (booking is null)
        {
            logger.LogWarning("BookingRescheduled {Id}: booking not found", evt.BookingId);
            return;
        }

        var client   = await clients.GetByIdAsync(booking.ClientId, ct);
        var employee = await employees.GetByIdAsync(booking.EmployeeId, ct);

        if (client?.Email is null || employee is null)
        {
            logger.LogWarning(
                "BookingRescheduled {Id}: missing data — client email: {HasEmail}, employee: {HasEmployee}",
                evt.BookingId, client?.Email is not null, employee is not null);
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
            NewStartsAt:  evt.NewTimeSlot.Start), ct);

        await hubNotifier.BookingRescheduledAsync(evt.TenantId, evt.BookingId, ct);
    }
}
