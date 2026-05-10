using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Bookings;
using Booknova.Domain.Bookings.Enums;
using Booknova.Domain.Bookings.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Infrastructure.Persistence.Repositories;

public class BookingRepository(AppDbContext db)
    : BaseRepository<Booking>(db), IBookingJobRepository
{
    public async Task<IList<Booking>> GetByEmployeeAndDateAsync(Guid employeeId, DateOnly date, CancellationToken ct = default)
    {
        var dayStart = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var dayEnd = date.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        return await Db.Bookings
            .Include(b => b.Slots)
            .Where(b => b.EmployeeId == employeeId
                     && b.Status != BookingStatus.Cancelled
                     && b.TimeSlot.Start >= dayStart
                     && b.TimeSlot.Start <= dayEnd)
            .ToListAsync(ct);
    }

    public async Task<bool> HasOverlapAsync(Guid employeeId, TimeSlot timeSlot, Guid? excludeBookingId = null, CancellationToken ct = default)
    {
        var query = Db.Bookings
            .Where(b => b.EmployeeId == employeeId
                     && b.Status != BookingStatus.Cancelled
                     && b.TimeSlot.Start < timeSlot.End
                     && b.TimeSlot.End > timeSlot.Start);

        if (excludeBookingId.HasValue)
            query = query.Where(b => b.Id != excludeBookingId.Value);

        return await query.AnyAsync(ct);
    }

    public async Task<IList<Booking>> GetByClientAsync(Guid clientId, CancellationToken ct = default) =>
        await Db.Bookings
            .Include(b => b.Slots)
            .Where(b => b.ClientId == clientId)
            .OrderByDescending(b => b.TimeSlot.Start)
            .ToListAsync(ct);

    public async Task<IList<Booking>> GetBySalonAndDateAsync(Guid salonId, DateOnly date, CancellationToken ct = default)
    {
        var dayStart = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var dayEnd = date.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        return await Db.Bookings
            .Include(b => b.Slots)
            .Where(b => b.SalonId == salonId
                     && b.TimeSlot.Start >= dayStart
                     && b.TimeSlot.Start <= dayEnd)
            .OrderBy(b => b.TimeSlot.Start)
            .ToListAsync(ct);
    }

    public async Task<IList<Booking>> GetUpcomingInWindowAsync(DateTime from, DateTime to, CancellationToken ct = default) =>
        await Db.Bookings
            .Where(b => b.Status == BookingStatus.Confirmed
                     && b.TimeSlot.Start >= from
                     && b.TimeSlot.Start <= to)
            .ToListAsync(ct);

    public async Task<IList<Booking>> GetExpiredConfirmedAsync(DateTime before, CancellationToken ct = default) =>
        await Db.Bookings
            .Where(b => b.Status == BookingStatus.Confirmed
                     && b.TimeSlot.End < before)
            .ToListAsync(ct);

    public async Task<IList<Booking>> GetBySalonAndDateRangeAsync(Guid salonId, DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        var start = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var end   = to.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc);

        return await Db.Bookings
            .Include(b => b.Slots)
            .Where(b => b.SalonId == salonId
                     && b.TimeSlot.Start >= start
                     && b.TimeSlot.Start <= end)
            .OrderBy(b => b.TimeSlot.Start)
            .ToListAsync(ct);
    }
}
