using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Loyalty.Commands.AddLoyaltyPoints;

public sealed record AddLoyaltyPointsCommand(
    Guid WalletId,
    int Points,
    string Reason = "Manual adjustment") : IRequest<Result<LoyaltyWalletDto>>;

public sealed record LoyaltyWalletDto(
    Guid Id,
    Guid ClientId,
    int Points,
    decimal CashbackBalance,
    string ReferralCode);
