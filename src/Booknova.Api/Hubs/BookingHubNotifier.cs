using Booknova.Application.Common.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace Booknova.Api.Hubs;

public sealed class BookingHubNotifier(IHubContext<BookingHub> hub) : IBookingHubNotifier
{
    public Task BookingCreatedAsync(Guid tenantId, Guid bookingId, CancellationToken ct = default) =>
        hub.Clients.Group($"tenant:{tenantId}")
           .SendAsync("BookingCreated", bookingId, ct);

    public Task BookingCancelledAsync(Guid tenantId, Guid bookingId, CancellationToken ct = default) =>
        hub.Clients.Group($"tenant:{tenantId}")
           .SendAsync("BookingCancelled", bookingId, ct);

    public Task BookingStatusChangedAsync(Guid tenantId, Guid bookingId, string newStatus, CancellationToken ct = default) =>
        hub.Clients.Group($"tenant:{tenantId}")
           .SendAsync("BookingStatusChanged", new { bookingId, newStatus }, ct);

    public Task BookingRescheduledAsync(Guid tenantId, Guid bookingId, CancellationToken ct = default) =>
        hub.Clients.Group($"tenant:{tenantId}")
           .SendAsync("BookingRescheduled", bookingId, ct);

    public Task QueueUpdatedAsync(Guid tenantId, Guid salonId, CancellationToken ct = default) =>
        hub.Clients.Group($"tenant:{tenantId}")
           .SendAsync("QueueUpdated", salonId, ct);
}
