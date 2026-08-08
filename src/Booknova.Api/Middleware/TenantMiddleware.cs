using Booknova.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Api.Middleware;

public sealed class TenantMiddleware(RequestDelegate next)
{
    private static readonly string[] _publicPaths =
        ["/api/auth/", "/swagger", "/hubs/", "/health", "/login", "/external-login", "/api/billing/webhook"];

    public async Task InvokeAsync(HttpContext context, AppDbContext db)
    {
        var path = context.Request.Path.Value ?? "";
        var isPublic = _publicPaths.Any(p =>
            path.StartsWith(p, StringComparison.OrdinalIgnoreCase));

        var hasTenantHeader = context.Request.Headers.TryGetValue("X-Tenant-Id", out var tenantHeaderValue);
        var hasTenantClaim = context.User.FindFirst("tenant_id") is not null;

        if (!isPublic && !hasTenantHeader && !hasTenantClaim)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new { error = "X-Tenant-Id header is required" });
            return;
        }

        if (hasTenantHeader && Guid.TryParse(tenantHeaderValue, out var tenantId))
        {
            var tenant = await db.Tenants
                .AsNoTracking()
                .Select(t => new { t.Id, t.IsActive })
                .FirstOrDefaultAsync(t => t.Id == tenantId, context.RequestAborted);

            if (tenant is not null && !tenant.IsActive)
            {
                context.Response.StatusCode = StatusCodes.Status402PaymentRequired;
                await context.Response.WriteAsJsonAsync(new
                {
                    error = "Account suspended",
                    detail = "Your subscription has lapsed. Please update your billing details to restore access."
                });
                return;
            }
        }

        await next(context);
    }
}
