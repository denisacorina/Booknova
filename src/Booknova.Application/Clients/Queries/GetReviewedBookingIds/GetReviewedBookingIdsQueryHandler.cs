using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Clients.Queries.GetReviewedBookingIds;

public sealed class GetReviewedBookingIdsQueryHandler(
    ICurrentUserService currentUser,
    IClientRepository clientRepo,
    IReviewRepository reviewRepo)
    : IRequestHandler<GetReviewedBookingIdsQuery, Result<IList<Guid>>>
{
    public async Task<Result<IList<Guid>>> Handle(GetReviewedBookingIdsQuery request, CancellationToken ct)
    {
        var email = currentUser.Email;
        if (string.IsNullOrWhiteSpace(email))
            return Result.Success<IList<Guid>>([]);

        var client = await clientRepo.GetByEmailAsync(email, ct);
        if (client is null)
            return Result.Success<IList<Guid>>([]);

        var bookingIds = await reviewRepo.GetBookingIdsByClientAsync(client.Id, ct);
        return Result.Success(bookingIds);
    }
}
