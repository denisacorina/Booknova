using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Tenants.Enums;
using Booknova.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Api.Endpoints;

public static class SubscriptionEndpoints
{
    public static WebApplication MapSubscriptionEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/subscription").WithTags("Subscription").RequireAuthorization();

        group.MapGet("/", async (ICurrentTenantService tenant, AppDbContext db, CancellationToken ct) =>
        {
            var tid = tenant.GetTenantIdOrThrow();
            var sub = await db.TenantSubscriptions
                .Where(x => x.TenantId == tid)
                .OrderByDescending(x => x.Plan)
                .FirstOrDefaultAsync(ct);

            if (sub is null)
                return Results.Ok(new SubscriptionDto("Free", null, false, GetFeatures(SubscriptionPlan.Free)));

            return Results.Ok(new SubscriptionDto(
                sub.Plan.ToString(),
                sub.ExpiresAt,
                sub.IsActive,
                GetFeatures(sub.Plan)));
        });

        group.MapPost("/", async (SubscribeRequest request, ICurrentTenantService tenant, AppDbContext db, CancellationToken ct) =>
        {
            var tid = tenant.GetTenantIdOrThrow();
            var tenantEntity = await db.Tenants.FirstOrDefaultAsync(x => x.Id == tid, ct);
            if (tenantEntity is null) return Results.NotFound();

            var sub = tenantEntity.Subscribe(request.Plan, request.ExpiresAt);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new SubscriptionDto(sub.Plan.ToString(), sub.ExpiresAt, sub.IsActive, GetFeatures(sub.Plan)));
        }).RequireAuthorization("AdminPolicy");

        return app;
    }

    private static IList<PlanFeatureDto> GetFeatures(SubscriptionPlan plan) =>
    [
        new("Unlimited bookings",        plan >= SubscriptionPlan.Starter),
        new("Multiple locations",        plan >= SubscriptionPlan.Pro),
        new("Custom domain",             plan >= SubscriptionPlan.WhiteLabel),
        new("White-label emails",        plan >= SubscriptionPlan.WhiteLabel),
        new("Online booking page",       plan >= SubscriptionPlan.Starter),
        new("White-label mobile app",    plan >= SubscriptionPlan.WhiteLabel),
        new("Academy / training",        plan is SubscriptionPlan.Academy or SubscriptionPlan.WhiteLabel or SubscriptionPlan.Enterprise),
        new("API access",                plan >= SubscriptionPlan.Enterprise),
        new("Priority support",          plan >= SubscriptionPlan.Pro),
        new("Analytics & reports",       plan >= SubscriptionPlan.Pro),
    ];

    public sealed record SubscriptionDto(
        string Plan, DateTime? ExpiresAt, bool IsActive, IList<PlanFeatureDto> Features);
    public sealed record PlanFeatureDto(string Label, bool Included);
    public sealed record SubscribeRequest(SubscriptionPlan Plan, DateTime ExpiresAt);
}
