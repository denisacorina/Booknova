using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Clients.Queries.GetReviewedBookingIds;

public sealed record GetReviewedBookingIdsQuery : IRequest<Result<IList<Guid>>>;
