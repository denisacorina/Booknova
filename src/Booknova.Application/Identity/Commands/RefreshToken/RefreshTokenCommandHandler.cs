using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Application.Identity.DTOs;
using Booknova.Domain.Identity;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Booknova.Application.Identity.Commands.RefreshTokens;

public sealed class RefreshTokenCommandHandler(
    IRefreshTokenRepository refreshTokenRepository,
    UserManager<AppUser> userManager,
    ITokenService tokenService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<RefreshTokenCommand, Result<TokenResponse>>
{
    public async Task<Result<TokenResponse>> Handle(RefreshTokenCommand request, CancellationToken ct)
    {
        var existing = await refreshTokenRepository.GetActiveByTokenAsync(request.RefreshToken, ct);
        if (existing is null || !existing.IsActive)
            return Result.Unauthorized();

        var user = await userManager.FindByIdAsync(existing.UserId.ToString());
        if (user is null || !user.IsActive)
            return Result.Unauthorized();

        existing.Revoke();

        var roles         = await userManager.GetRolesAsync(user);
        var newAccess     = tokenService.GenerateAccessToken(user, roles);
        var newRefresh    = tokenService.GenerateRefreshToken();

        var newToken = new Domain.Identity.RefreshToken(
            user.Id, newRefresh, DateTime.UtcNow.AddDays(30));

        await refreshTokenRepository.AddAsync(newToken, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(new TokenResponse(
            newAccess, newRefresh, DateTime.UtcNow.AddHours(1),
            user.Id, user.TenantId!.Value, user.Email!, user.FullName, roles));
    }
}
