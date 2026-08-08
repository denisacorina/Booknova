using Booknova.Domain.Loyalty;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations.Loyalty;

public class LoyaltyWalletConfiguration : IEntityTypeConfiguration<LoyaltyWallet>
{
    public void Configure(EntityTypeBuilder<LoyaltyWallet> builder)
    {
        builder.ToTable("LoyaltyWallets");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CashbackBalance).HasPrecision(18, 2);
        builder.Property(x => x.ReferralCode).HasMaxLength(30);
        builder.HasIndex(x => new { x.TenantId, x.ClientId }).IsUnique();
    }
}
