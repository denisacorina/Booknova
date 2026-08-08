using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using MediatR;

namespace Booknova.Application.Loyalty.Queries.GetLoyaltyLeaderboard;

public sealed class GetLoyaltyLeaderboardQueryHandler(
    ILoyaltyRepository loyaltyRepository)
    : IRequestHandler<GetLoyaltyLeaderboardQuery, Result<IReadOnlyList<LeaderboardEntryDto>>>
{
    public async Task<Result<IReadOnlyList<LeaderboardEntryDto>>> Handle(GetLoyaltyLeaderboardQuery request, CancellationToken ct)
    {
        var topN = Math.Clamp(request.TopN, 1, 100);
        var items = await loyaltyRepository.GetLeaderboardAsync(topN, ct);

        var result = items
            .Select(x => new LeaderboardEntryDto(x.Rank, x.ClientId, x.ClientName, x.Points))
            .ToList();

        return Result.Success<IReadOnlyList<LeaderboardEntryDto>>(result);
    }
}
