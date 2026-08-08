using Booknova.Application.Common.Interfaces;
using Booknova.Domain.Loyalty;
using Microsoft.EntityFrameworkCore;

namespace Booknova.Infrastructure.Persistence.Repositories;

public class LoyaltyRepository(AppDbContext db) : ILoyaltyRepository
{
    // ── Wallet ────────────────────────────────────────────────────────────────

    public async Task<LoyaltyWallet?> GetWalletByIdAsync(Guid walletId, CancellationToken ct = default) =>
        await db.LoyaltyWallets.FirstOrDefaultAsync(w => w.Id == walletId, ct);

    public async Task<LoyaltyWallet?> GetWalletByClientIdAsync(Guid clientId, CancellationToken ct = default) =>
        await db.LoyaltyWallets.FirstOrDefaultAsync(w => w.ClientId == clientId, ct);

    public async Task<bool> WalletExistsForClientAsync(Guid clientId, CancellationToken ct = default) =>
        await db.LoyaltyWallets.AnyAsync(w => w.ClientId == clientId, ct);

    public async Task AddWalletAsync(LoyaltyWallet wallet, CancellationToken ct = default) =>
        await db.LoyaltyWallets.AddAsync(wallet, ct);

    public async Task<LoyaltyWallet?> GetWalletByReferralCodeAsync(string referralCode, CancellationToken ct = default) =>
        await db.LoyaltyWallets.FirstOrDefaultAsync(w => w.ReferralCode == referralCode, ct);

    // ── Referrals ─────────────────────────────────────────────────────────────

    public async Task<ReferralRecord?> GetReferralByReferrerAndReferredAsync(
        Guid referrerClientId, Guid referredClientId, CancellationToken ct = default) =>
        await db.ReferralRecords.FirstOrDefaultAsync(
            r => r.ReferrerClientId == referrerClientId && r.ReferredClientId == referredClientId, ct);

    public async Task<IList<ReferralRecord>> GetReferralsByReferrerClientAsync(Guid referrerClientId, CancellationToken ct = default) =>
        await db.ReferralRecords.AsNoTracking()
            .Where(r => r.ReferrerClientId == referrerClientId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

    public async Task AddReferralAsync(ReferralRecord referral, CancellationToken ct = default) =>
        await db.ReferralRecords.AddAsync(referral, ct);

    // ── Leaderboard ───────────────────────────────────────────────────────────

    public async Task<IList<LoyaltyWalletLeaderboardItem>> GetLeaderboardAsync(int topN, CancellationToken ct = default)
    {
        var rows = await db.LoyaltyWallets.AsNoTracking()
            .OrderByDescending(w => w.Points)
            .Take(topN)
            .Join(
                db.Clients.AsNoTracking(),
                w => w.ClientId,
                c => c.Id,
                (w, c) => new { w.ClientId, ClientName = c.FirstName + " " + c.LastName, w.Points })
            .ToListAsync(ct);

        return rows
            .Select((r, idx) => new LoyaltyWalletLeaderboardItem(r.ClientId, r.ClientName, r.Points, idx + 1))
            .ToList();
    }

    // ── Rebooking ─────────────────────────────────────────────────────────────

    public async Task<IList<RebookingCandidateItem>> GetRebookingCandidatesAsync(int olderThanDays, CancellationToken ct = default)
    {
        var cutoff = DateTime.UtcNow.AddDays(-Math.Abs(olderThanDays));

        var rows = await db.Bookings.AsNoTracking()
            .Where(x => x.TimeSlot.End <= cutoff)
            .GroupBy(x => x.ClientId)
            .Join(
                db.Clients.AsNoTracking(),
                g => g.Key,
                c => c.Id,
                (g, c) => new RebookingCandidateItem(
                    g.Key,
                    c.FirstName + " " + c.LastName,
                    g.Max(x => x.TimeSlot.End)))
            .ToListAsync(ct);

        return rows;
    }
}
