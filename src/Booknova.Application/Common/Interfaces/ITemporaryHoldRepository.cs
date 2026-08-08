using Booknova.Domain.Bookings;
using Booknova.Domain.Bookings.ValueObjects;

namespace Booknova.Application.Common.Interfaces;

public interface ITemporaryHoldRepository : IRepository<TemporaryHold>
{
    Task<bool> HasOverlappingHoldAsync(Guid employeeId, TimeSlot timeSlot, CancellationToken ct = default);
}
