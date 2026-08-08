using Ardalis.Result;
using MediatR;

namespace Booknova.Application.Loyalty.Commands.CreateReferral;

public sealed record CreateReferralCommand(
    Guid ReferrerClientId,
    Guid ReferredClientId,
    int RewardPoints) : IRequest<Result<ReferralCreatedDto>>;

public sealed record ReferralCreatedDto(Guid Id);
