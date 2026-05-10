using Booknova.Domain.Bookings;
using Booknova.Domain.Bookings.ValueObjects;

namespace Booknova.Application.Common.Interfaces;

public interface ITemporaryHoldRepository : IRepository<TemporaryHold>
{
    Task<IList<TemporaryHold>> GetActiveByEmployeeAndDateAsync(Guid employeeId, DateOnly date, CancellationToken ct = default);
    Task<TemporaryHold?> GetBySessionKeyAsync(string sessionKey, CancellationToken ct = default);
    Task<bool> HasActiveOverlapAsync(Guid employeeId, TimeSlot timeSlot, string? excludeSessionKey = null, CancellationToken ct = default);
    Task DeleteExpiredAsync(CancellationToken ct = default);
}
