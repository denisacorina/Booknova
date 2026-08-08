using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Loyalty.Queries.GetReferralsByClient;

public sealed record GetReferralsByClientQuery(Guid ClientId) : IRequest<Result<IReadOnlyList<ReferralRecordDto>>>;

public sealed record ReferralRecordDto(
    Guid Id,
    Guid ReferrerClientId,
    Guid ReferredClientId,
    int RewardPoints,
    DateTime CreatedAt);
