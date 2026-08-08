using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Booknova.Domain.Identity;
using Hangfire.Dashboard;
using Microsoft.IdentityModel.Tokens;

namespace Booknova.Api.Auth;

public sealed class HangfireDashboardAuthorizationFilter(IConfiguration configuration) : IDashboardAuthorizationFilter
{
    private static readonly HashSet<string> AdminRoles =
    [
        AppRole.Names.SuperAdmin,
        AppRole.Names.TenantAdmin,
        AppRole.Names.SalonManager
    ];

    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();

        var token = httpContext.Request.Headers.Authorization.FirstOrDefault()?.Replace("Bearer ", string.Empty)
            ?? httpContext.Request.Query["access_token"].FirstOrDefault()
            ?? httpContext.Request.Cookies["hangfire_token"];

        if (string.IsNullOrWhiteSpace(token))
            return false;

        try
        {
            var jwtKey = configuration["Jwt:Key"]
                ?? throw new InvalidOperationException("Jwt:Key not configured");

            var handler = new JwtSecurityTokenHandler();
            var principal = handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = configuration["Jwt:Issuer"] ?? "booknova-api",
                ValidAudience = configuration["Jwt:Audience"] ?? "booknova-clients",
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                ClockSkew = TimeSpan.Zero
            }, out _);

            var roles = principal.FindAll(System.Security.Claims.ClaimTypes.Role)
                .Select(c => c.Value)
                .ToHashSet();

            return roles.Overlaps(AdminRoles);
        }
        catch
        {
            return false;
        }
    }
}
