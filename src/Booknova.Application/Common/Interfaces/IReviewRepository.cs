using Booknova.Domain.Reviews;

namespace Booknova.Application.Common.Interfaces;

public interface IReviewRepository : IRepository<Review>
{
    Task<IList<Guid>> GetBookingIdsByClientAsync(Guid clientId, CancellationToken ct = default);
}
