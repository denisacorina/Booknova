using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Bookings.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Booknova.Application.Bookings.EventHandlers;

public sealed class BookingCreatedHandler(
    IClientRepository clients,
    IEmployeeRepository employees,
    IBookingRepository bookings,
    IServiceRepository services,
    ISalonRepository salons,
    IBookingNotificationService notifications,
    IBookingHubNotifier hubNotifier,
    ILogger<BookingCreatedHandler> logger)
    : INotificationHandler<BookingCreated>
{
    public async Task Handle(BookingCreated evt, CancellationToken ct)
    {
        var client   = await clients.GetByIdAsync(evt.ClientId, ct);
        var employee = await employees.GetByIdAsync(evt.EmployeeId, ct);
        var booking  = await bookings.GetByIdAsync(evt.BookingId, ct);

        if (client?.Email is null || employee is null || booking is null)
        {
            logger.LogWarning(
                "BookingCreated {Id}: missing data — client email: {HasEmail}, employee: {HasEmployee}",
                evt.BookingId, client?.Email is not null, employee is not null);
            return;
        }

        var serviceId   = booking.Slots.FirstOrDefault()?.ServiceId;
        var service     = serviceId.HasValue ? await services.GetByIdAsync(serviceId.Value, ct) : null;
        var salon       = await salons.GetByIdAsync(booking.SalonId, ct);

        await notifications.SendBookingConfirmedAsync(new BookingConfirmedNotification(
            ClientEmail:  client.Email.Value,
            ClientName:   client.FullName,
            ServiceName:  service?.Name ?? "Appointment",
            EmployeeName: employee.FullName,
            SalonName:    salon?.Name ?? "Your salon",
            StartsAt:     evt.TimeSlot.Start), ct);

        await hubNotifier.BookingCreatedAsync(evt.TenantId, evt.BookingId, ct);
    }
}
