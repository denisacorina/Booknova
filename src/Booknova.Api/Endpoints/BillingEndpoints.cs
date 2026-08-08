using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Tenants;
using Booknova.Domain.Tenants.Enums;
using Booknova.Infrastructure.Billing;
using Booknova.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;

namespace Booknova.Api.Endpoints;

public static class BillingEndpoints
{
    public static WebApplication MapBillingEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/billing").WithTags("Billing").RequireAuthorization();

        // POST /api/billing/checkout?plan=Starter
        group.MapPost("/checkout", async (
            string plan,
            ICurrentTenantService tenantService,
            IStripeService stripeService,
            IOptions<StripeSettings> settings,
            AppDbContext db,
            IConfiguration config,
            CancellationToken ct) =>
        {
            if (!Enum.TryParse<SubscriptionPlan>(plan, ignoreCase: true, out var subscriptionPlan) || subscriptionPlan == SubscriptionPlan.Free)
                return Results.BadRequest(new { error = "Invalid or non-upgradable plan" });

            if (!settings.Value.PriceIds.TryGetValue(plan, out var priceId))
                return Results.BadRequest(new { error = $"No Stripe price configured for plan '{plan}'" });

            var tenantId = tenantService.GetTenantIdOrThrow();
            var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, ct);
            if (tenant is null) return Results.NotFound();

            if (string.IsNullOrEmpty(tenant.StripeCustomerId))
                return Results.Problem("Stripe customer not yet provisioned for this tenant. Try again shortly.");

            var baseUrl = config["App:BaseUrl"] ?? "http://localhost:5173";
            var url = await stripeService.CreateCheckoutSessionAsync(
                tenant.StripeCustomerId, priceId, tenantId,
                successUrl: $"{baseUrl}/billing/success?session_id={{CHECKOUT_SESSION_ID}}",
                cancelUrl: $"{baseUrl}/billing",
                ct);

            return Results.Ok(new { url });
        });

        // GET /api/billing/portal
        group.MapGet("/portal", async (
            ICurrentTenantService tenantService,
            IStripeService stripeService,
            AppDbContext db,
            IConfiguration config,
            CancellationToken ct) =>
        {
            var tenantId = tenantService.GetTenantIdOrThrow();
            var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, ct);
            if (tenant is null) return Results.NotFound();
            if (string.IsNullOrEmpty(tenant.StripeCustomerId))
                return Results.Problem("No billing account found. Contact support.");

            var baseUrl = config["App:BaseUrl"] ?? "http://localhost:5173";
            var url = await stripeService.CreatePortalSessionAsync(
                tenant.StripeCustomerId, returnUrl: $"{baseUrl}/billing", ct);

            return Results.Ok(new { url });
        });

        // POST /api/billing/webhook  (anonymous — Stripe signature verified below)
        app.MapPost("/api/billing/webhook", async (
            HttpRequest request,
            IOptions<StripeSettings> settings,
            AppDbContext db,
            ILogger<Program> logger,
            CancellationToken ct) =>
        {
            var json = await new StreamReader(request.Body).ReadToEndAsync(ct);
            var signature = request.Headers["Stripe-Signature"].FirstOrDefault() ?? string.Empty;

            Event stripeEvent;
            try
            {
                stripeEvent = EventUtility.ConstructEvent(json, signature, settings.Value.WebhookSecret);
            }
            catch (StripeException ex)
            {
                logger.LogWarning("Stripe webhook signature verification failed: {Message}", ex.Message);
                return Results.Unauthorized();
            }

            logger.LogInformation("Stripe webhook: {EventType} {EventId}", stripeEvent.Type, stripeEvent.Id);

            await (stripeEvent.Type switch
            {
                EventTypes.CheckoutSessionCompleted    => HandleCheckoutCompletedAsync(stripeEvent, db, logger, ct),
                EventTypes.InvoicePaymentSucceeded     => HandlePaymentSucceededAsync(stripeEvent, db, logger, ct),
                EventTypes.InvoicePaymentFailed        => HandlePaymentFailedAsync(stripeEvent, db, logger, ct),
                EventTypes.CustomerSubscriptionDeleted => HandleSubscriptionDeletedAsync(stripeEvent, db, logger, ct),
                EventTypes.CustomerSubscriptionUpdated => HandleSubscriptionUpdatedAsync(stripeEvent, db, logger, ct),
                _                                      => Task.CompletedTask
            });

            return Results.Ok();
        }).AllowAnonymous();

        return app;
    }

    // ── Webhook handlers ──────────────────────────────────────────────────────

    private static async Task HandleCheckoutCompletedAsync(Event e, AppDbContext db, ILogger logger, CancellationToken ct)
    {
        var session = e.Data.Object as Session;
        if (session is null) return;

        // tenantId is stored in session-level Metadata (set in StripeService.CreateCheckoutSessionAsync)
        if (!session.Metadata.TryGetValue("tenantId", out var tenantIdStr) || !Guid.TryParse(tenantIdStr, out var tenantId))
            return;

        var subscriptionId = session.SubscriptionId;
        if (string.IsNullOrEmpty(subscriptionId)) return;

        // Fetch the subscription from Stripe to get the price details
        var subService = new SubscriptionService();
        var stripeSub = await subService.GetAsync(subscriptionId, cancellationToken: ct);
        if (stripeSub is null) return;

        var tenant = await db.Tenants.Include(t => t.Subscriptions).FirstOrDefaultAsync(t => t.Id == tenantId, ct);
        if (tenant is null) return;

        var priceId = stripeSub.Items.Data.FirstOrDefault()?.Price.Id ?? string.Empty;
        var plan = MapPriceIdToPlan(priceId, db);

        // Use first subscription item's period end; falls back to 30 days if not set yet
        var periodEnd = stripeSub.Items.Data.FirstOrDefault()?.CurrentPeriodEnd
            ?? DateTime.UtcNow.AddDays(30);

        tenant.SubscribeStripe(plan, periodEnd, stripeSub.Id, priceId, stripeSub.Status);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Tenant {TenantId} activated plan {Plan} via Stripe sub {SubId}", tenantId, plan, stripeSub.Id);
    }

    private static async Task HandlePaymentSucceededAsync(Event e, AppDbContext db, ILogger logger, CancellationToken ct)
    {
        var invoice = e.Data.Object as Invoice;
        if (invoice is null) return;

        // In Stripe.net 51 (API 2025-02-24), use invoice.Subscription.Id for the subscription ID
        var subscriptionId = invoice.Parent?.SubscriptionDetails?.SubscriptionId;
        if (string.IsNullOrEmpty(subscriptionId)) return;

        var sub = await db.TenantSubscriptions.FirstOrDefaultAsync(s => s.StripeSubscriptionId == subscriptionId, ct);
        if (sub is null) return;

        // Use invoice.PeriodEnd for the billing period end date (reliable in all API versions)
        var periodEnd = invoice.PeriodEnd > DateTime.UtcNow ? invoice.PeriodEnd : DateTime.UtcNow.AddDays(30);
        sub.UpdateStripeStatus("active", periodEnd);

        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Id == sub.TenantId, ct);
        if (tenant is { IsActive: false })
            tenant.Activate();

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Payment succeeded for sub {SubId}, new period ends {PeriodEnd}", subscriptionId, periodEnd);
    }

    private static async Task HandlePaymentFailedAsync(Event e, AppDbContext db, ILogger logger, CancellationToken ct)
    {
        var invoice = e.Data.Object as Invoice;
        if (invoice is null) return;

        var subscriptionId = invoice.Parent?.SubscriptionDetails?.SubscriptionId;
        if (string.IsNullOrEmpty(subscriptionId)) return;

        var sub = await db.TenantSubscriptions.FirstOrDefaultAsync(s => s.StripeSubscriptionId == subscriptionId, ct);
        if (sub is null) return;

        sub.UpdateStripeStatus("past_due");
        await db.SaveChangesAsync(ct);

        logger.LogWarning("Payment failed for sub {SubId}, tenant {TenantId}", subscriptionId, sub.TenantId);
    }

    private static async Task HandleSubscriptionDeletedAsync(Event e, AppDbContext db, ILogger logger, CancellationToken ct)
    {
        var stripeSub = e.Data.Object as Subscription;
        if (stripeSub is null) return;

        var sub = await db.TenantSubscriptions.FirstOrDefaultAsync(s => s.StripeSubscriptionId == stripeSub.Id, ct);
        if (sub is null) return;

        sub.Cancel();

        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Id == sub.TenantId, ct);
        tenant?.Suspend("Stripe subscription canceled or payment unrecoverable");

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Sub {SubId} deleted — tenant {TenantId} suspended", stripeSub.Id, sub.TenantId);
    }

    private static async Task HandleSubscriptionUpdatedAsync(Event e, AppDbContext db, ILogger logger, CancellationToken ct)
    {
        var stripeSub = e.Data.Object as Subscription;
        if (stripeSub is null) return;

        var sub = await db.TenantSubscriptions.FirstOrDefaultAsync(s => s.StripeSubscriptionId == stripeSub.Id, ct);
        if (sub is null) return;

        // Status update only; period end comes from invoice events
        sub.UpdateStripeStatus(stripeSub.Status);
        await db.SaveChangesAsync(ct);
    }

    private static SubscriptionPlan MapPriceIdToPlan(string priceId, AppDbContext db)
    {
        // In production: look up the price ID against your configured price table
        // For now, default to Starter; callers set real price IDs per plan in appsettings
        return SubscriptionPlan.Starter;
    }
}
