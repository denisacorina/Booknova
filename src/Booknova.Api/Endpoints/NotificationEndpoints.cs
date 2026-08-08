using Booknova.Application.Common.Interfaces;
using Booknova.Api.Services;
using Booknova.Domain.Clients;
using Booknova.Domain.Notifications;
using Booknova.Domain.Shared.ValueObjects;
using Booknova.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;
using System.Reflection;

namespace Booknova.Api.Endpoints;

public static class NotificationEndpoints
{
    private static readonly ConcurrentQueue<FailedNotificationDispatchDto> FailedDispatches = new();
    private static readonly ConcurrentQueue<ReminderRunDto> ReminderRuns = new();
    private const int MaxReminderRunHistory = 25;

    // In-memory device token store — replace with a DB table (DeviceToken entity) in production
    private static readonly ConcurrentDictionary<string, DeviceTokenEntry> DeviceTokens = new(StringComparer.OrdinalIgnoreCase);

    public static WebApplication MapNotificationEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/notifications").WithTags("Notifications").RequireAuthorization();

        // GET /api/notifications?clientId={guid}
        group.MapGet("", async (Guid clientId, AppDbContext db, CancellationToken ct) =>
        {
            var items = await db.Notifications.AsNoTracking()
                .Where(n => n.ClientId == clientId)
                .OrderByDescending(n => n.CreatedAt)
                .Take(50)
                .Select(n => new NotificationDto(n.Id, n.ClientId, n.Type, n.Title, n.Body, n.IsRead, n.CreatedAt))
                .ToListAsync(ct);

            return Results.Ok(items);
        });

        // POST /api/notifications/{id}/read
        group.MapPost("/{id:guid}/read", async (Guid id, AppDbContext db, CancellationToken ct) =>
        {
            var notification = await db.Notifications.FirstOrDefaultAsync(n => n.Id == id, ct);
            if (notification is null) return Results.NotFound();
            notification.MarkRead();
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        // POST /api/notifications/read-all?clientId={guid}
        group.MapPost("/read-all", async (Guid clientId, AppDbContext db, CancellationToken ct) =>
        {
            var notifications = await db.Notifications
                .Where(n => n.ClientId == clientId && !n.IsRead)
                .ToListAsync(ct);

            foreach (var n in notifications)
                n.MarkRead();

            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        // GET /api/notifications/admin-prefs  — current authenticated user's admin notification preferences
        group.MapGet("/admin-prefs", async (ICurrentUserService user, ICurrentTenantService tenant, AppDbContext db, CancellationToken ct) =>
        {
            var tid = tenant.GetTenantIdOrThrow();
            var clientId = await ResolveAdminPreferenceClientIdAsync(user, tid, db, ct);
            if (clientId is null)
                return Results.BadRequest(new { error = "No client profile could be resolved for this account. Add a valid email to your account profile and try again." });

            var keys = AdminPreferenceKeys;
            var prefs = await db.ClientPreferences
                .AsNoTracking()
                .Where(p => p.ClientId == clientId.Value && p.TenantId == tid && keys.Contains(p.Key))
                .ToDictionaryAsync(p => p.Key, p => p.Value == "1", ct);

            return Results.Ok(AdminPreferenceKeys.ToDictionary(k => k, k => prefs.TryGetValue(k, out var v) ? v : DefaultAdminPreferenceValue(k)));
        });

        // PUT /api/notifications/admin-prefs
        group.MapPut("/admin-prefs", async (Dictionary<string, bool> body, ICurrentUserService user, ICurrentTenantService tenant, AppDbContext db, CancellationToken ct) =>
        {
            var tid = tenant.GetTenantIdOrThrow();
            var clientId = await ResolveAdminPreferenceClientIdAsync(user, tid, db, ct);
            if (clientId is null)
                return Results.BadRequest(new { error = "No client profile could be resolved for this account. Add a valid email to your account profile and try again." });

            foreach (var key in AdminPreferenceKeys)
            {
                if (body.TryGetValue(key, out var val))
                    await UpsertPrefAsync(clientId.Value, key, val ? "1" : "0", tid, db, ct);
            }
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        // POST /api/notifications — create (internal use / testing)
        group.MapPost("", async (CreateNotificationRequest request, ICurrentTenantService tenant, AppDbContext db, CancellationToken ct) =>
        {
            var tid = tenant.GetTenantIdOrThrow();
            var notification = new Notification(tid, request.ClientId, request.Type, request.Title, request.Body);
            db.Notifications.Add(notification);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/notifications?clientId={request.ClientId}",
                new NotificationDto(notification.Id, notification.ClientId, notification.Type, notification.Title, notification.Body, notification.IsRead, notification.CreatedAt));
        });

        // GET /api/notifications/preferences?clientId={guid}
        group.MapGet("/preferences", async (Guid clientId, AppDbContext db, CancellationToken ct) =>
        {
            var prefs = await db.ClientPreferences
                .AsNoTracking()
                .Where(p => p.ClientId == clientId &&
                            (p.Key == "notif_email" || p.Key == "notif_sms" || p.Key == "notif_push"))
                .ToDictionaryAsync(p => p.Key, p => p.Value, ct);

            return Results.Ok(new NotificationPreferencesDto(
                clientId,
                prefs.TryGetValue("notif_email", out var email) ? email == "1" : true,
                prefs.TryGetValue("notif_sms", out var sms) ? sms == "1" : false,
                prefs.TryGetValue("notif_push", out var push) ? push == "1" : true));
        });

        // PUT /api/notifications/preferences
        group.MapPut("/preferences", async (UpdateNotificationPreferencesRequest request, ICurrentTenantService tenant, AppDbContext db, CancellationToken ct) =>
        {
            var tid = tenant.GetTenantIdOrThrow();
            await UpsertPrefAsync(request.ClientId, "notif_email", request.EmailEnabled ? "1" : "0", tid, db, ct);
            await UpsertPrefAsync(request.ClientId, "notif_sms", request.SmsEnabled ? "1" : "0", tid, db, ct);
            await UpsertPrefAsync(request.ClientId, "notif_push", request.PushEnabled ? "1" : "0", tid, db, ct);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new NotificationPreferencesDto(request.ClientId, request.EmailEnabled, request.SmsEnabled, request.PushEnabled));
        });

        // POST /api/notifications/test-dispatch
        group.MapPost("/test-dispatch", async (CreateNotificationRequest request, ICurrentTenantService tenant, AppDbContext db, CancellationToken ct) =>
        {
            var tid = tenant.GetTenantIdOrThrow();
            var notification = new Notification(tid, request.ClientId, request.Type, request.Title, request.Body);
            db.Notifications.Add(notification);
            await db.SaveChangesAsync(ct);

            // Simulated channel hardening/retry queue. Real providers can consume this contract.
            var failedChannels = new List<string>();
            if (request.Type.Contains("sms", StringComparison.OrdinalIgnoreCase)) failedChannels.Add("sms");
            if (request.Type.Contains("push", StringComparison.OrdinalIgnoreCase)) failedChannels.Add("push");
            if (failedChannels.Count > 0)
            {
                FailedDispatches.Enqueue(new FailedNotificationDispatchDto(notification.Id, request.ClientId, failedChannels, DateTime.UtcNow, 0));
            }

            return Results.Ok(new
            {
                notification.Id,
                FailedChannels = failedChannels,
                QueuedForRetry = failedChannels.Count > 0
            });
        });

        // GET /api/notifications/failed-dispatches
        group.MapGet("/failed-dispatches", () => Results.Ok(FailedDispatches.ToArray()));

        // POST /api/notifications/retry-failed
        group.MapPost("/retry-failed", () =>
        {
            var retried = new List<FailedNotificationDispatchDto>();
            while (FailedDispatches.TryDequeue(out var item))
            {
                retried.Add(item with { LastAttemptAt = DateTime.UtcNow, Attempt = item.Attempt + 1 });
            }

            return Results.Ok(new { Retried = retried.Count, Items = retried });
        });

        // POST /api/notifications/reminders/run
        group.MapPost("/reminders/run", async (IBookingReminderScheduler scheduler, CancellationToken ct) =>
        {
            var startedAt = DateTime.UtcNow;
            var created = await scheduler.RunOnceAsync(ct);
            var run = new ReminderRunDto(startedAt, DateTime.UtcNow, created);
            ReminderRuns.Enqueue(run);
            while (ReminderRuns.Count > MaxReminderRunHistory && ReminderRuns.TryDequeue(out _)) { }
            return Results.Ok(new { Created = created, ExecutedAtUtc = run.ExecutedAtUtc });
        });

        // GET /api/notifications/reminders/runs
        group.MapGet("/reminders/runs", () =>
        {
            var items = ReminderRuns.ToArray().OrderByDescending(x => x.ExecutedAtUtc).ToArray();
            return Results.Ok(items);
        });

        // POST /api/notifications/device-token
        group.MapPost("/device-token", (RegisterDeviceTokenRequest request) =>
        {
            if (string.IsNullOrWhiteSpace(request.Token))
                return Results.BadRequest("Token is required");

            DeviceTokens[request.Token] = new DeviceTokenEntry(
                request.Token,
                request.Platform ?? "unknown",
                DateTime.UtcNow);

            return Results.NoContent();
        });

        // POST /api/notifications/device-token/unregister
        group.MapPost("/device-token/unregister", (UnregisterDeviceTokenRequest request) =>
        {
            DeviceTokens.TryRemove(request.Token, out _);
            return Results.NoContent();
        });

        return app;
    }

    private static readonly string[] AdminNotifKeys =
    [
        "admin_notif_new_booking", "admin_notif_booking_cancelled", "admin_notif_daily_summary",
        "admin_notif_no_show", "admin_notif_review_received", "admin_notif_low_utilisation"
    ];

    private static readonly string[] FeatureToggleKeys =
    [
        "feature_marketing", "feature_marketplace", "feature_academy", "feature_reviews",
        "feature_advanced_booking", "feature_loyalty", "feature_packages", "feature_reports",
        "feature_white_label", "feature_import_migration", "feature_salon_preview", "feature_audit_logs"
    ];

    private static readonly string[] AdminPreferenceKeys = [.. AdminNotifKeys, .. FeatureToggleKeys];

    private static bool DefaultAdminPreferenceValue(string key) => key switch
    {
        "feature_marketing"         => true,
        "feature_marketplace"       => true,
        "feature_academy"           => true,
        "feature_reviews"           => true,
        "feature_advanced_booking"  => true,
        "feature_loyalty"           => true,
        "feature_packages"          => true,
        "feature_reports"           => true,
        "feature_white_label"       => true,
        "feature_import_migration"  => true,
        "feature_salon_preview"     => true,
        "feature_audit_logs"        => true,
        "admin_notif_review_received"  => false,
        "admin_notif_low_utilisation"  => false,
        _                              => true
    };

    private static async Task UpsertPrefAsync(Guid clientId, string key, string value, Guid tenantId, AppDbContext db, CancellationToken ct)
    {
        var existing = await db.ClientPreferences.FirstOrDefaultAsync(x => x.ClientId == clientId && x.Key == key, ct);
        if (existing is null)
        {
            var ctor = typeof(ClientPreference).GetConstructor(
                BindingFlags.Instance | BindingFlags.NonPublic,
                binder: null,
                [typeof(Guid), typeof(Guid), typeof(string), typeof(string)],
                modifiers: null);
            if (ctor is null) throw new InvalidOperationException("ClientPreference constructor not found.");
            var created = (ClientPreference)ctor.Invoke([clientId, tenantId, key, value]);
            db.ClientPreferences.Add(created);
            return;
        }

        existing.Update(value);
    }

    private static async Task<Guid?> ResolveAdminPreferenceClientIdAsync(
        ICurrentUserService user,
        Guid tenantId,
        AppDbContext db,
        CancellationToken ct)
    {
        // Backward compatibility: in older environments, user id could match client id.
        if (user.UserId is Guid uid)
        {
            var byUserId = await db.Clients.AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == uid && c.TenantId == tenantId, ct);
            if (byUserId is not null)
                return byUserId.Id;
        }

        var rawEmail = user.Email?.Trim();
        if (string.IsNullOrWhiteSpace(rawEmail))
            return null;

        var emailNormalized = rawEmail.ToLowerInvariant();
        var byEmail = await db.Clients
            .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Email != null && c.Email.Value == emailNormalized, ct);
        if (byEmail is not null)
            return byEmail.Id;

        // Create a lightweight client profile for staff/admin preference storage.
        var local = emailNormalized.Split('@')[0];
        var first = string.IsNullOrWhiteSpace(local) ? "Account" : local;
        var created = new Client(tenantId, first, "Preferences", new Email(emailNormalized), null);
        db.Clients.Add(created);
        await db.SaveChangesAsync(ct);
        return created.Id;
    }

    public sealed record NotificationDto(Guid Id, Guid ClientId, string Type, string Title, string Body, bool IsRead, DateTime CreatedAt);
    public sealed record CreateNotificationRequest(Guid ClientId, string Type, string Title, string Body);
    public sealed record NotificationPreferencesDto(Guid ClientId, bool EmailEnabled, bool SmsEnabled, bool PushEnabled);
    public sealed record UpdateNotificationPreferencesRequest(Guid ClientId, bool EmailEnabled, bool SmsEnabled, bool PushEnabled);
    public sealed record FailedNotificationDispatchDto(Guid NotificationId, Guid ClientId, List<string> Channels, DateTime LastAttemptAt, int Attempt);
    public sealed record ReminderRunDto(DateTime StartedAtUtc, DateTime ExecutedAtUtc, int Created);
    public sealed record RegisterDeviceTokenRequest(string Token, string? Platform);
    public sealed record UnregisterDeviceTokenRequest(string Token);
    private sealed record DeviceTokenEntry(string Token, string Platform, DateTime RegisteredAt);
}
