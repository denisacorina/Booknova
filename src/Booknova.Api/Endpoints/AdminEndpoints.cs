using Booknova.Domain.Admin;
using Booknova.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Api.Endpoints;

public static class AdminEndpoints
{
    public static WebApplication MapAdminEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/admin").WithTags("Admin").RequireAuthorization("AdminPolicy");

        group.MapGet("/dashboard", async (AppDbContext db, CancellationToken ct) =>
        {
            var tenants = await db.Tenants.IgnoreQueryFilters().CountAsync(ct);
            var suspended = await db.TenantModerations.CountAsync(x => x.IsSuspended, ct);
            var countries = await db.CountryTaxSettings.CountAsync(ct);
            return Results.Ok(new { tenants, suspended, countries });
        });

        group.MapPost("/tenants/{tenantId:guid}/moderation", async (Guid tenantId, ModerateTenantRequest request, AppDbContext db, CancellationToken ct) =>
        {
            var item = await db.TenantModerations.FirstOrDefaultAsync(x => x.TenantId == tenantId, ct);
            if (item is null)
            {
                item = new TenantModeration(tenantId, request.IsSuspended, request.Reason);
                db.TenantModerations.Add(item);
            }
            else
            {
                item.Update(request.IsSuspended, request.Reason);
            }

            var tenant = await db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == tenantId, ct);
            if (tenant is not null)
            {
                if (request.IsSuspended) tenant.Suspend(request.Reason ?? "Suspended by admin");
                else tenant.Activate();
            }

            await db.SaveChangesAsync(ct);
            return Results.Ok();
        }).RequireAuthorization("SuperAdminPolicy");

        group.MapPost("/country-tax", async (UpsertCountryTaxRequest request, AppDbContext db, CancellationToken ct) =>
        {
            var existing = await db.CountryTaxSettings.FirstOrDefaultAsync(x => x.CountryCode == request.CountryCode.ToUpper(), ct);
            if (existing is null)
            {
                existing = new CountryTaxSetting(request.CountryCode.ToUpper(), request.CountryName, request.CurrencyCode.ToUpper(), request.TaxPercent, request.IsActive);
                db.CountryTaxSettings.Add(existing);
            }
            else
            {
                existing.Update(request.CountryName, request.CurrencyCode.ToUpper(), request.TaxPercent, request.IsActive);
            }

            await db.SaveChangesAsync(ct);
            return Results.Ok(existing);
        });

        group.MapGet("/country-tax", async (AppDbContext db, CancellationToken ct) =>
        {
            var items = await db.CountryTaxSettings.AsNoTracking()
                .OrderBy(x => x.CountryCode)
                .ToListAsync(ct);
            return Results.Ok(items);
        });

        group.MapGet("/tenants", async (AppDbContext db, CancellationToken ct) =>
        {
            var items = await db.Tenants.IgnoreQueryFilters().AsNoTracking()
                .OrderBy(x => x.Name)
                .Select(x => new { x.Id, x.Name, x.Slug })
                .ToListAsync(ct);
            return Results.Ok(items);
        });

        return app;
    }

    public sealed record ModerateTenantRequest(bool IsSuspended, string? Reason);
    public sealed record UpsertCountryTaxRequest(string CountryCode, string CountryName, string CurrencyCode, decimal TaxPercent, bool IsActive);
}
