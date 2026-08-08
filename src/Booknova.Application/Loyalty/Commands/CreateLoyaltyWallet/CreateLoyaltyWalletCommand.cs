using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Loyalty.Commands.CreateLoyaltyWallet;

public sealed record CreateLoyaltyWalletCommand(
    Guid ClientId,
    string ReferralCode,
    string? UsedReferralCode = null) : IRequest<Result<LoyaltyWalletCreatedDto>>;

public sealed record LoyaltyWalletCreatedDto(Guid Id, string ReferralCode);
