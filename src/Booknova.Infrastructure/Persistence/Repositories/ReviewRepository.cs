using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Reviews;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Infrastructure.Persistence.Repositories;

public class ReviewRepository(AppDbContext db) : BaseRepository<Review>(db), IReviewRepository
{
    public async Task<IList<Guid>> GetBookingIdsByClientAsync(Guid clientId, CancellationToken ct = default) =>
        await Db.Set<Review>()
            .AsNoTracking()
            .Where(r => r.ClientId == clientId)
            .Select(r => r.BookingId)
            .ToListAsync(ct);
}
