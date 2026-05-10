using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Application.Identity.DTOs;
using Booknova.Domain.Identity;
using Booknova.Domain.Salons;
using Booknova.Domain.Salons.ValueObjects;
using Booknova.Domain.Tenants;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Booknova.Application.Identity.Commands.ExternalLogin;

public sealed class ExternalLoginCommandHandler(
    UserManager<AppUser> userManager,
    ITenantRepository tenantRepository,
    ISalonRepository salonRepository,
    IUnitOfWork unitOfWork,
    ITokenService tokenService)
    : IRequestHandler<ExternalLoginCommand, Result<TokenResponse>>
{
    public async Task<Result<TokenResponse>> Handle(ExternalLoginCommand request, CancellationToken ct)
    {
        var user = await userManager.FindByLoginAsync(request.Provider, request.ProviderUserId)
            ?? await userManager.FindByEmailAsync(request.Email);

        if (user is null)
        {
            user = await CreateUserAsync(request, ct);
        }
        else
        {
            await EnsureExternalLoginLinkedAsync(user, request);
            await EnsureTenantAsync(user, ct);
        }

        if (!user.IsActive)
            return Result.Forbidden();

        var roles = await userManager.GetRolesAsync(user);
        var accessToken = tokenService.GenerateAccessToken(user, roles);
        var refreshToken = tokenService.GenerateRefreshToken();

        return Result.Success(new TokenResponse(
            accessToken,
            refreshToken,
            DateTime.UtcNow.AddHours(1),
            user.Id,
            user.TenantId!.Value,
            user.Email!,
            user.FullName,
            roles));
    }

    private async Task<AppUser> CreateUserAsync(ExternalLoginCommand request, CancellationToken ct)
    {
        var firstName = string.IsNullOrWhiteSpace(request.FirstName) ? "Booknova" : request.FirstName.Trim();
        var lastName = string.IsNullOrWhiteSpace(request.LastName) ? "User" : request.LastName.Trim();
        var tenantName = $"{firstName} {lastName}'s Studio";
        var slug = await CreateUniqueSlugAsync(tenantName, ct);

        var tenant = new Tenant(tenantName, slug);
        await tenantRepository.AddAsync(tenant, ct);

        var salon = new Salon(tenant.Id, tenantName);
        salon.AddLocation("Main location", new Address("To be configured", "To be configured", "To be configured"));
        await salonRepository.AddAsync(salon, ct);

        var user = new AppUser(firstName, lastName, request.Email);
        user.AssignTenant(tenant.Id);

        var createResult = await userManager.CreateAsync(user);
        if (!createResult.Succeeded)
            throw new InvalidOperationException(string.Join(", ", createResult.Errors.Select(e => e.Description)));

        await userManager.AddToRoleAsync(user, AppRole.Names.TenantAdmin);
        await userManager.AddLoginAsync(user, new UserLoginInfo(
            request.Provider,
            request.ProviderUserId,
            request.Provider));

        await unitOfWork.SaveChangesAsync(ct);
        return user;
    }

    private async Task EnsureExternalLoginLinkedAsync(AppUser user, ExternalLoginCommand request)
    {
        var logins = await userManager.GetLoginsAsync(user);
        if (logins.Any(login => login.LoginProvider == request.Provider && login.ProviderKey == request.ProviderUserId))
            return;

        await userManager.AddLoginAsync(user, new UserLoginInfo(
            request.Provider,
            request.ProviderUserId,
            request.Provider));
    }

    private async Task EnsureTenantAsync(AppUser user, CancellationToken ct)
    {
        if (user.TenantId.HasValue)
            return;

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

    private async Task<string> CreateUniqueSlugAsync(string name, CancellationToken ct)
    {
        var normalizedChars = name
            .ToLowerInvariant()
            .Select(ch => char.IsLetterOrDigit(ch) ? ch : '-')
            .ToArray();

        var baseSlug = string.Join("-",
            new string(normalizedChars).Split('-', StringSplitOptions.RemoveEmptyEntries));

        var slug = string.IsNullOrWhiteSpace(baseSlug) ? "workspace" : baseSlug;
        if (await tenantRepository.GetBySlugAsync(slug, ct) is null)
            return slug;

        return $"{slug}-{Guid.NewGuid():N}"[..Math.Min(slug.Length + 9, 100)];
    }
}
