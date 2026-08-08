using Booknova.Domain.Loyalty;

namespace Booknova.Application.Common.Interfaces;

public interface ILoyaltyRepository
{
    Task<LoyaltyWallet?> GetWalletByIdAsync(Guid walletId, CancellationToken ct = default);
    Task<LoyaltyWallet?> GetWalletByClientIdAsync(Guid clientId, CancellationToken ct = default);
    Task<bool> WalletExistsForClientAsync(Guid clientId, CancellationToken ct = default);
    Task AddWalletAsync(LoyaltyWallet wallet, CancellationToken ct = default);

    Task<ReferralRecord?> GetReferralByReferrerAndReferredAsync(Guid referrerClientId, Guid referredClientId, CancellationToken ct = default);
    Task<LoyaltyWallet?> GetWalletByReferralCodeAsync(string referralCode, CancellationToken ct = default);
    Task<IList<ReferralRecord>> GetReferralsByReferrerClientAsync(Guid referrerClientId, CancellationToken ct = default);
    Task AddReferralAsync(ReferralRecord referral, CancellationToken ct = default);

    Task<IList<LoyaltyWalletLeaderboardItem>> GetLeaderboardAsync(int topN, CancellationToken ct = default);
    Task<IList<RebookingCandidateItem>> GetRebookingCandidatesAsync(int olderThanDays, CancellationToken ct = default);
}

public sealed record LoyaltyWalletLeaderboardItem(Guid ClientId, string ClientName, int Points, int Rank);
public sealed record RebookingCandidateItem(Guid ClientId, string ClientName, DateTime LastVisit);
