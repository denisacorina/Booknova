using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Loyalty.Queries.GetLoyaltyWallet;

/// <summary>Gets the loyalty wallet for a client, including recent referrals.</summary>
public sealed record GetLoyaltyWalletQuery(Guid ClientId) : IRequest<Result<LoyaltyWalletDetailDto>>;

public sealed record LoyaltyWalletDetailDto(
    Guid Id,
    Guid ClientId,
    int Points,
    decimal CashbackBalance,
    string ReferralCode,
    IReadOnlyList<ReferralSummaryDto> RecentReferrals);

public sealed record ReferralSummaryDto(
    Guid Id,
    Guid ReferredClientId,
    int RewardPoints,
    DateTime CreatedAt);
