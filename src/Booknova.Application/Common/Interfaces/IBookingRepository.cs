using Booknova.Domain.Bookings;
using Booknova.Domain.Bookings.ValueObjects;

namespace Booknova.Application.Common.Interfaces;

public interface IBookingRepository : IRepository<Booking>
{
    Task<IList<Booking>> GetByEmployeeAndDateAsync(Guid employeeId, DateOnly date, CancellationToken ct = default);
    Task<bool> HasOverlapAsync(Guid employeeId, TimeSlot timeSlot, Guid? excludeBookingId = null, CancellationToken ct = default);
    Task<IList<Booking>> GetByClientAsync(Guid clientId, CancellationToken ct = default);
    Task<IList<Booking>> GetBySalonAndDateAsync(Guid salonId, DateOnly date, CancellationToken ct = default);
    Task<IList<Booking>> GetBySalonAndDateRangeAsync(Guid salonId, DateOnly from, DateOnly to, CancellationToken ct = default);
}
