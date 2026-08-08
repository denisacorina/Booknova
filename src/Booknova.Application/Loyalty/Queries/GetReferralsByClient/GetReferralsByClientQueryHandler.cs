using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Loyalty.Queries.GetReferralsByClient;

public sealed class GetReferralsByClientQueryHandler(
    ILoyaltyRepository loyaltyRepository)
    : IRequestHandler<GetReferralsByClientQuery, Result<IReadOnlyList<ReferralRecordDto>>>
{
    public async Task<Result<IReadOnlyList<ReferralRecordDto>>> Handle(GetReferralsByClientQuery request, CancellationToken ct)
    {
        var referrals = await loyaltyRepository.GetReferralsByReferrerClientAsync(request.ClientId, ct);

        var result = referrals
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new ReferralRecordDto(r.Id, r.ReferrerClientId, r.ReferredClientId, r.RewardPoints, r.CreatedAt))
            .ToList();

        return Result.Success<IReadOnlyList<ReferralRecordDto>>(result);
    }
}
