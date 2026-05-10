using Booknova.Domain.Bookings;

namespace Booknova.Application.Common.Interfaces;

// Extended interface used exclusively by background jobs (Booknova.Worker).
// Application command/query handlers must not depend on this interface.
public interface IBookingJobRepository : IBookingRepository
{
    Task<IList<Booking>> GetUpcomingInWindowAsync(DateTime from, DateTime to, CancellationToken ct = default);
    Task<IList<Booking>> GetExpiredConfirmedAsync(DateTime before, CancellationToken ct = default);
}
