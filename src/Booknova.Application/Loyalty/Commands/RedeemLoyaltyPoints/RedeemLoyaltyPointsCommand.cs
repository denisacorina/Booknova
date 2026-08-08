using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Loyalty.Commands.RedeemLoyaltyPoints;

public sealed record RedeemLoyaltyPointsCommand(
    Guid WalletId,
    int Cost,
    string RewardTitle) : IRequest<Result<RedeemResultDto>>;

public sealed record RedeemResultDto(
    Guid Id,
    Guid ClientId,
    int RemainingPoints,
    decimal CashbackBalance,
    string ReferralCode);
