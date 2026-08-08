using Ardalis.Result;
using Booknova.Application.Common.Interfaces;
using Booknova.Application.Identity.DTOs;
using Booknova.Domain.Identity;
using Booknova.Domain.Salons;
using Booknova.Domain.Salons.ValueObjects;
using Booknova.Domain.Tenants;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Booknova.Application.Identity.Commands.RegisterUser;

public sealed class RegisterUserCommandHandler(
    UserManager<AppUser> userManager,
    ITenantRepository tenantRepository,
    ISalonRepository salonRepository,
    IUnitOfWork unitOfWork,
    ITokenService tokenService,
    IRefreshTokenRepository refreshTokenRepository,
    IStripeService stripeService,
    ILogger<RegisterUserCommandHandler> logger)
    : IRequestHandler<RegisterUserCommand, Result<TokenResponse>>
{
    public async Task<Result<TokenResponse>> Handle(RegisterUserCommand request, CancellationToken ct)
    {
        var existingUser = await userManager.FindByEmailAsync(request.Email);
        if (existingUser is not null)
            return Result.Conflict("A user with this email already exists");

        var businessName = string.IsNullOrWhiteSpace(request.BusinessName)
            ? $"{request.FirstName} {request.LastName}'s Studio"
            : request.BusinessName.Trim();

        var slug = await CreateUniqueSlugAsync(businessName, ct);
        var tenant = new Tenant(businessName, slug);
        await tenantRepository.AddAsync(tenant, ct);

        var salon = new Salon(tenant.Id, businessName);
        salon.AddLocation("Main location", new Address("To be configured", "To be configured", "To be configured"));
        await salonRepository.AddAsync(salon, ct);

        var user = new AppUser(request.FirstName, request.LastName, request.Email);
        user.AssignTenant(tenant.Id);

        var result = await userManager.CreateAsync(user, request.Password);

        if (!result.Succeeded)
            return Result.Error(new ErrorList(result.Errors.Select(e => e.Description).ToArray()));

        await userManager.AddToRoleAsync(user, AppRole.Names.TenantAdmin);
        await unitOfWork.SaveChangesAsync(ct);

        try
        {
            var customerId = await stripeService.CreateCustomerAsync(tenant.Id, businessName, request.Email, ct);
            tenant.SetStripeCustomer(customerId);
            await unitOfWork.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Stripe customer creation failed for tenant {TenantId} — proceeding without Stripe", tenant.Id);
        }

        var roles = await userManager.GetRolesAsync(user);

        var accessToken = tokenService.GenerateAccessToken(user, roles);
        var refreshToken = tokenService.GenerateRefreshToken();
        var expiresAt = DateTime.UtcNow.AddHours(1);

        var refreshTokenEntity = new RefreshToken(user.Id, refreshToken, DateTime.UtcNow.AddDays(30));
        await refreshTokenRepository.AddAsync(refreshTokenEntity, ct);
        await unitOfWork.SaveChangesAsync(ct);

        return Result.Success(new TokenResponse(
            accessToken, refreshToken, expiresAt,
            user.Id, tenant.Id, user.Email!, user.FullName, roles));
    }

    private async Task<string> CreateUniqueSlugAsync(string name, CancellationToken ct)
    {
        var normalizedChars = name
            .ToLowerInvariant()
            .Select(ch => char.IsLetterOrDigit(ch) ? ch : '-')
            .ToArray();

        var baseSlug = string.Join("-",
            new string(normalizedChars)
            .Split('-', StringSplitOptions.RemoveEmptyEntries));

        var slug = string.IsNullOrWhiteSpace(baseSlug) ? "workspace" : baseSlug;
        if (await tenantRepository.GetBySlugAsync(slug, ct) is null)
            return slug;

        return $"{slug}-{Guid.NewGuid():N}"[..Math.Min(slug.Length + 9, 100)];
    }
}
