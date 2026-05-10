using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Application.Identity.DTOs;
using Booknova.Domain.Identity;
using Booknova.Domain.Salons;
using Booknova.Domain.Salons.ValueObjects;
using Booknova.Domain.Tenants;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Booknova.Application.Identity.Commands.Login;

public sealed class LoginCommandHandler(
    UserManager<AppUser> userManager,
    SignInManager<AppUser> signInManager,
    ITenantRepository tenantRepository,
    ISalonRepository salonRepository,
    IUnitOfWork unitOfWork,
    ITokenService tokenService,
    IRefreshTokenRepository refreshTokenRepository)
    : IRequestHandler<LoginCommand, Result<TokenResponse>>
{
    public async Task<Result<TokenResponse>> Handle(LoginCommand request, CancellationToken ct)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null || !user.IsActive)
            return Result.Unauthorized();

        var signInResult = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!signInResult.Succeeded)
            return signInResult.IsLockedOut
                ? Result.Error("Account is temporarily locked. Try again later.")
                : Result.Unauthorized();

        if (user.TenantId is null)
        {
            var tenantName = $"{user.FullName}'s Studio";
            var tenant = new Tenant(tenantName, $"workspace-{user.Id:N}"[..26]);
            await tenantRepository.AddAsync(tenant, ct);

            var salon = new Salon(tenant.Id, tenantName);
            salon.AddLocation("Main location", new Address("To be configured", "To be configured", "To be configured"));
            await salonRepository.AddAsync(salon, ct);

            user.AssignTenant(tenant.Id);
            await userManager.UpdateAsync(user);
            await unitOfWork.SaveChangesAsync(ct);
        }

        var roles        = await userManager.GetRolesAsync(user);
        var accessToken  = tokenService.GenerateAccessToken(user, roles);
        var refreshToken = tokenService.GenerateRefreshToken();

        var storedRefresh = new Domain.Identity.RefreshToken(
            user.Id, refreshToken, DateTime.UtcNow.AddDays(30));
        await refreshTokenRepository.AddAsync(storedRefresh, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(new TokenResponse(
            accessToken, refreshToken, DateTime.UtcNow.AddHours(1),
            user.Id, user.TenantId!.Value, user.Email!, user.FullName, roles));
    }
}
