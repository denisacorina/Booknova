using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Loyalty.Queries.GetLoyaltyLeaderboard;

public sealed record GetLoyaltyLeaderboardQuery(int TopN = 10) : IRequest<Result<IReadOnlyList<LeaderboardEntryDto>>>;

public sealed record LeaderboardEntryDto(
    int Rank,
    Guid ClientId,
    string ClientName,
    int Points);
