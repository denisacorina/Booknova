using Booknova.Application.Common.Interfaces;
using Booknova.Domain.AdvancedBooking;
using Booknova.Domain.Bookings;
using Booknova.Domain.Bookings.Enums;
using Booknova.Domain.Bookings.ValueObjects;
using Booknova.Domain.Shared.ValueObjects;
using Booknova.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Collections.Concurrent;
using System.Data;

namespace Booknova.Api.Endpoints;

public static class AdvancedBookingEndpoints
{
    private static readonly ConcurrentDictionary<Guid, WaitlistClaimTokenState> WaitlistClaimTokens = new();

    public static WebApplication MapAdvancedBookingEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/advanced-booking").WithTags("AdvancedBooking").RequireAuthorization();

        group.MapPost("/group", async (CreateGroupBookingRequest request, ICurrentTenantService tenant, AppDbContext db, CancellationToken ct) =>
        {
            var tid = tenant.GetTenantIdOrThrow();

            if (request.Items is null || request.Items.Count == 0)
                return Results.BadRequest("At least one booking item is required.");

            var hasSalon = await db.Salons.AsNoTracking().AnyAsync(s => s.Id == request.SalonId, ct);
            if (!hasSalon)
                return Results.NotFound("Salon not found.");

            var hasLocation = await db.SalonLocations.AsNoTracking()
                .AnyAsync(l => l.Id == request.LocationId && l.SalonId == request.SalonId, ct);
            if (!hasLocation)
                return Results.BadRequest("Location does not belong to the selected salon.");

            var normalizedItems = new List<(int Index, GroupBookingItem Item, DateTime StartUtc, DateTime EndUtc)>(request.Items.Count);
            for (var i = 0; i < request.Items.Count; i++)
            {
                var item = request.Items[i];
                if (string.IsNullOrWhiteSpace(item.Currency))
                    return Results.BadRequest($"Item {i + 1}: Currency is required.");
                if (item.PriceAmount < 0)
                    return Results.BadRequest($"Item {i + 1}: Price cannot be negative.");

                DateTime startUtc;
                DateTime endUtc;
                try
                {
                    startUtc = item.StartsAt.Kind == DateTimeKind.Utc ? item.StartsAt : item.StartsAt.ToUniversalTime();
                    endUtc = item.EndsAt.Kind == DateTimeKind.Utc ? item.EndsAt : item.EndsAt.ToUniversalTime();
                    _ = new TimeSlot(startUtc, endUtc);
                }
                catch (ArgumentException ex)
                {
                    return Results.BadRequest($"Item {i + 1}: {ex.Message}");
                }

                normalizedItems.Add((i + 1, item, startUtc, endUtc));
            }

            var employeeIds = normalizedItems.Select(x => x.Item.EmployeeId).Distinct().ToList();
            var clientIds = normalizedItems.Select(x => x.Item.ClientId).Distinct().ToList();

            var employees = await db.Employees.AsNoTracking()
                .Where(e => employeeIds.Contains(e.Id) && e.SalonId == request.SalonId)
                .ToListAsync(ct);
            if (employees.Count != employeeIds.Count)
                return Results.BadRequest("One or more employees are missing or do not belong to the selected salon.");
            if (employees.Any(e => !e.IsActive))
                return Results.Conflict("One or more selected employees are inactive.");

            var clients = await db.Clients.AsNoTracking()
                .Where(c => clientIds.Contains(c.Id))
                .ToListAsync(ct);
            if (clients.Count != clientIds.Count)
                return Results.BadRequest("One or more clients were not found.");
            var blacklistedClient = clients.FirstOrDefault(c => c.IsBlacklisted);
            if (blacklistedClient is not null)
            {
                var reason = string.IsNullOrWhiteSpace(blacklistedClient.BlacklistReason)
                    ? "A selected client is blacklisted."
                    : $"A selected client is blacklisted: {blacklistedClient.BlacklistReason}";
                return Results.Conflict(reason);
            }

            // Same-request overlap guard per employee.
            foreach (var grp in normalizedItems.GroupBy(x => x.Item.EmployeeId))
            {
                var ordered = grp.OrderBy(x => x.StartUtc).ToList();
                for (var i = 1; i < ordered.Count; i++)
                {
                    if (ordered[i].StartUtc < ordered[i - 1].EndUtc)
                    {
                        return Results.Conflict(
                            $"Items {ordered[i - 1].Index} and {ordered[i].Index} overlap for the same employee.");
                    }
                }
            }

            var minStart = normalizedItems.Min(x => x.StartUtc);
            var maxEnd = normalizedItems.Max(x => x.EndUtc);
            var groupId = Guid.NewGuid();
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);

            var existingBookings = await db.Bookings.AsNoTracking()
                .Where(b =>
                    b.SalonId == request.SalonId &&
                    employeeIds.Contains(b.EmployeeId) &&
                    b.Status != BookingStatus.Cancelled &&
                    b.TimeSlot.Start < maxEnd &&
                    b.TimeSlot.End > minStart)
                .Select(b => new { b.EmployeeId, b.TimeSlot.Start, b.TimeSlot.End, b.Status })
                .ToListAsync(ct);

            var nowUtc = DateTime.UtcNow;
            var activeHolds = await db.TemporaryHolds.AsNoTracking()
                .Where(h =>
                    employeeIds.Contains(h.EmployeeId) &&
                    h.ExpiresAt > nowUtc &&
                    h.TimeSlot.Start < maxEnd &&
                    h.TimeSlot.End > minStart)
                .Select(h => new { h.EmployeeId, h.TimeSlot.Start, h.TimeSlot.End })
                .ToListAsync(ct);

            var blockedSlots = await db.BlockedSlots.AsNoTracking()
                .Where(bs =>
                    bs.SalonId == request.SalonId &&
                    (bs.EmployeeId == null || employeeIds.Contains(bs.EmployeeId.Value)) &&
                    bs.TimeSlot.Start < maxEnd &&
                    bs.TimeSlot.End > minStart)
                .Select(bs => new { bs.EmployeeId, bs.TimeSlot.Start, bs.TimeSlot.End, bs.Reason })
                .ToListAsync(ct);

            foreach (var item in normalizedItems)
            {
                var bookingConflict = existingBookings.Any(b =>
                    b.EmployeeId == item.Item.EmployeeId &&
                    b.Start < item.EndUtc &&
                    b.End > item.StartUtc);
                if (bookingConflict)
                {
                    return Results.Conflict(
                        $"Item {item.Index}: selected slot is already booked for this employee.");
                }

                var holdConflict = activeHolds.Any(h =>
                    h.EmployeeId == item.Item.EmployeeId &&
                    h.Start < item.EndUtc &&
                    h.End > item.StartUtc);
                if (holdConflict)
                {
                    return Results.Conflict(
                        $"Item {item.Index}: selected slot is temporarily held by another user.");
                }

                var blockedConflict = blockedSlots.Any(bs =>
                    (bs.EmployeeId is null || bs.EmployeeId == item.Item.EmployeeId) &&
                    bs.Start < item.EndUtc &&
                    bs.End > item.StartUtc);
                if (blockedConflict)
                {
                    return Results.Conflict(
                        $"Item {item.Index}: selected slot overlaps a blocked time window.");
                }
            }

            foreach (var item in normalizedItems)
            {
                var booking = new Booking(
                    tid,
                    request.SalonId,
                    request.LocationId,
                    item.Item.EmployeeId,
                    item.Item.ClientId,
                    new TimeSlot(item.StartUtc, item.EndUtc),
                    new Money(item.Item.PriceAmount, item.Item.Currency),
                    request.Notes);

                db.Bookings.Add(booking);
            }

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return Results.Ok(new { GroupBookingId = groupId, Count = normalizedItems.Count });
        });

        group.MapPost("/recurring", async (CreateRecurringTemplateRequest request, ICurrentTenantService tenant, AppDbContext db, CancellationToken ct) =>
        {
            var template = new RecurringBookingTemplate(tenant.GetTenantIdOrThrow(), request.SalonId, request.EmployeeId, request.ClientId, request.ServiceId, request.DayOfWeek, request.StartTime, request.DurationMinutes, request.Occurrences);
            db.RecurringBookingTemplates.Add(template);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/advanced-booking/recurring/{template.Id}", new { template.Id });
        });

        group.MapPost("/family-members", async (CreateFamilyMemberRequest request, ICurrentTenantService tenant, AppDbContext db, CancellationToken ct) =>
        {
            var item = new FamilyMember(tenant.GetTenantIdOrThrow(), request.ClientId, request.Name, request.Relation);
            db.FamilyMembers.Add(item);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/advanced-booking/family-members/{item.Id}", new { item.Id });
        });

        group.MapGet("/family-members", async (Guid clientId, AppDbContext db, CancellationToken ct) =>
        {
            var items = await db.FamilyMembers.AsNoTracking()
                .Where(x => x.ClientId == clientId)
                .OrderBy(x => x.Name)
                .Select(x => new FamilyMemberDto(x.Id, x.ClientId, x.Name, x.Relation))
                .ToListAsync(ct);
            return Results.Ok(items);
        });

        group.MapDelete("/family-members/{id:guid}", async (Guid id, AppDbContext db, CancellationToken ct) =>
        {
            var item = await db.FamilyMembers.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();
            db.FamilyMembers.Remove(item);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        group.MapPost("/waitlist", async (CreateWaitlistEntryRequest request, ICurrentTenantService tenant, AppDbContext db, CancellationToken ct) =>
        {
            var alreadyOnWaitlist = await db.WaitlistEntries.AnyAsync(x =>
                x.ClientId == request.ClientId &&
                x.SalonId == request.SalonId &&
                x.Date == request.Date &&
                x.ServiceId == request.ServiceId &&
                x.EmployeeId == request.EmployeeId &&
                !x.IsNotified, ct);
            if (alreadyOnWaitlist)
                return Results.Conflict("You are already on the waitlist for this day.");

            var item = new WaitlistEntry(tenant.GetTenantIdOrThrow(), request.SalonId, request.EmployeeId, request.ServiceId, request.ClientId, request.Date);
            db.WaitlistEntries.Add(item);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/advanced-booking/waitlist/{item.Id}", new { item.Id });
        });

        group.MapPost("/queue", async (CreateQueueEntryRequest request, ICurrentTenantService tenant, AppDbContext db, CancellationToken ct) =>
        {
            var existingActive = await db.QueueEntries.AsNoTracking()
                .Where(x => x.SalonId == request.SalonId && x.ClientId == request.ClientId && !x.Served)
                .OrderBy(x => x.JoinedAt)
                .ThenBy(x => x.Id)
                .FirstOrDefaultAsync(ct);
            if (existingActive is not null)
                return Results.Conflict(new { existingActive.Id, existingActive.Position });

            var position = await db.QueueEntries.CountAsync(x => x.SalonId == request.SalonId && !x.Served, ct) + 1;
            var item = new QueueEntry(tenant.GetTenantIdOrThrow(), request.SalonId, request.ClientId, request.ServiceId, position);
            db.QueueEntries.Add(item);
            await db.SaveChangesAsync(ct);
            return Results.Created($"/api/advanced-booking/queue/{item.Id}", new { item.Id, item.Position });
        });

        group.MapGet("/recurring", async (Guid salonId, AppDbContext db, CancellationToken ct) =>
        {
            var items = await db.RecurringBookingTemplates.AsNoTracking()
                .Where(x => x.SalonId == salonId)
                .OrderBy(x => x.DayOfWeek).ThenBy(x => x.StartTime)
                .Select(x => new RecurringTemplateDto(x.Id, x.SalonId, x.EmployeeId, x.ClientId, x.ServiceId, x.DayOfWeek, x.StartTime, x.DurationMinutes, x.Occurrences))
                .ToListAsync(ct);
            return Results.Ok(items);
        });

        group.MapDelete("/recurring/{id:guid}", async (Guid id, AppDbContext db, CancellationToken ct) =>
        {
            var item = await db.RecurringBookingTemplates.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();
            db.RecurringBookingTemplates.Remove(item);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        group.MapGet("/waitlist", async (Guid salonId, AppDbContext db, CancellationToken ct) =>
        {
            var items = await db.WaitlistEntries.AsNoTracking()
                .Where(x => x.SalonId == salonId && !x.IsNotified)
                .OrderBy(x => x.Date)
                .Select(x => new WaitlistEntryDto(x.Id, x.SalonId, x.EmployeeId, x.ServiceId, x.ClientId, x.Date, x.IsNotified, x.IsAccepted))
                .ToListAsync(ct);
            return Results.Ok(items);
        });

        group.MapDelete("/waitlist/{id:guid}", async (Guid id, AppDbContext db, CancellationToken ct) =>
        {
            var item = await db.WaitlistEntries.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();
            db.WaitlistEntries.Remove(item);
            WaitlistClaimTokens.TryRemove(id, out _);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        group.MapPost("/waitlist/{id:guid}/claim-token", async (Guid id, AppDbContext db, CancellationToken ct) =>
        {
            var item = await db.WaitlistEntries.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (item.IsAccepted) return Results.Conflict("Waitlist entry already accepted.");

            var now = DateTime.UtcNow;
            if (WaitlistClaimTokens.TryGetValue(id, out var existing) && existing.ExpiresAtUtc > now)
            {
                return Results.Ok(new WaitlistClaimTokenResponse(existing.Token, existing.ExpiresAtUtc));
            }

            var token = Convert.ToHexString(Guid.NewGuid().ToByteArray());
            var expiresAtUtc = now.AddSeconds(45);
            WaitlistClaimTokens[id] = new WaitlistClaimTokenState(token, expiresAtUtc);
            return Results.Ok(new WaitlistClaimTokenResponse(token, expiresAtUtc));
        });

        group.MapPost("/waitlist/{id:guid}/claim", async (Guid id, WaitlistClaimRequest request, AppDbContext db, CancellationToken ct) =>
        {
            var item = await db.WaitlistEntries.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();
            if (item.IsAccepted) return Results.Conflict("Waitlist entry already accepted.");

            if (!WaitlistClaimTokens.TryGetValue(id, out var state))
                return Results.BadRequest("No active claim token.");

            if (!string.Equals(state.Token, request.Token, StringComparison.Ordinal))
                return Results.BadRequest("Invalid claim token.");

            if (DateTime.UtcNow > state.ExpiresAtUtc)
                return Results.BadRequest("Claim token expired.");

            item.MarkNotified();
            item.MarkAccepted();
            WaitlistClaimTokens.TryRemove(id, out _);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new WaitlistClaimResultResponse(item.Id, true, DateTime.UtcNow));
        });

        group.MapGet("/queue", async (Guid salonId, AppDbContext db, CancellationToken ct) =>
        {
            var rawItems = await db.QueueEntries.AsNoTracking()
                .Where(x => x.SalonId == salonId && !x.Served)
                .OrderBy(x => x.JoinedAt)
                .ThenBy(x => x.Id)
                .Select(x => new { x.Id, x.SalonId, x.ClientId, x.ServiceId, x.JoinedAt, x.Served })
                .ToListAsync(ct);

            var items = rawItems
                .Select((x, idx) => new QueueEntryDto(x.Id, x.SalonId, x.ClientId, x.ServiceId, idx + 1, x.JoinedAt, x.Served))
                .ToList();
            return Results.Ok(items);
        });

        group.MapPost("/queue/{id:guid}/serve", async (
            Guid id,
            AppDbContext db,
            ICurrentTenantService tenant,
            IBookingHubNotifier hubNotifier,
            CancellationToken ct) =>
        {
            var item = await db.QueueEntries.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (item is null) return Results.NotFound();
            item.MarkServed();

            var remaining = await db.QueueEntries
                .Where(x => x.SalonId == item.SalonId && !x.Served)
                .OrderBy(x => x.JoinedAt)
                .ThenBy(x => x.Id)
                .ToListAsync(ct);

            for (var i = 0; i < remaining.Count; i++)
                remaining[i].SetPosition(i + 1);

            await db.SaveChangesAsync(ct);

            var tenantId = tenant.GetTenantIdOrThrow();
            await hubNotifier.QueueUpdatedAsync(tenantId, item.SalonId, ct);

            return Results.NoContent();
        });

        return app;
    }

    public sealed record GroupBookingItem(Guid EmployeeId, Guid ClientId, DateTime StartsAt, DateTime EndsAt, decimal PriceAmount, string Currency);
    public sealed record CreateGroupBookingRequest(Guid SalonId, Guid LocationId, string? Notes, List<GroupBookingItem> Items);
    public sealed record CreateRecurringTemplateRequest(Guid SalonId, Guid EmployeeId, Guid ClientId, Guid ServiceId, DayOfWeek DayOfWeek, TimeOnly StartTime, int DurationMinutes, int Occurrences);
    public sealed record RecurringTemplateDto(Guid Id, Guid SalonId, Guid EmployeeId, Guid ClientId, Guid ServiceId, DayOfWeek DayOfWeek, TimeOnly StartTime, int DurationMinutes, int Occurrences);
    public sealed record CreateFamilyMemberRequest(Guid ClientId, string Name, string Relation);
    public sealed record FamilyMemberDto(Guid Id, Guid ClientId, string Name, string Relation);
    public sealed record CreateWaitlistEntryRequest(Guid SalonId, Guid? EmployeeId, Guid? ServiceId, Guid ClientId, DateOnly Date);
    public sealed record WaitlistEntryDto(Guid Id, Guid SalonId, Guid? EmployeeId, Guid? ServiceId, Guid ClientId, DateOnly Date, bool IsNotified, bool IsAccepted);
    public sealed record WaitlistClaimTokenResponse(string Token, DateTime ExpiresAtUtc);
    public sealed record WaitlistClaimRequest(string Token);
    public sealed record WaitlistClaimResultResponse(Guid WaitlistEntryId, bool Accepted, DateTime AcceptedAtUtc);
    private sealed record WaitlistClaimTokenState(string Token, DateTime ExpiresAtUtc);
    public sealed record CreateQueueEntryRequest(Guid SalonId, Guid ClientId, Guid? ServiceId);
    public sealed record QueueEntryDto(Guid Id, Guid SalonId, Guid ClientId, Guid? ServiceId, int Position, DateTime JoinedAt, bool Served);
}
