namespace Booknova.Application.Common.Interfaces;

public interface IBookingHubNotifier
{
    Task BookingCreatedAsync(Guid tenantId, Guid bookingId, CancellationToken ct = default);
    Task BookingCancelledAsync(Guid tenantId, Guid bookingId, CancellationToken ct = default);
    Task BookingStatusChangedAsync(Guid tenantId, Guid bookingId, string newStatus, CancellationToken ct = default);
    Task BookingRescheduledAsync(Guid tenantId, Guid bookingId, CancellationToken ct = default);
    Task QueueUpdatedAsync(Guid tenantId, Guid salonId, CancellationToken ct = default);
}
