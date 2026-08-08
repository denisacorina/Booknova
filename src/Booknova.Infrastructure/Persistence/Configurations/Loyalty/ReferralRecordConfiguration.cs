using Booknova.Domain.Loyalty;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations.Loyalty;

public class ReferralRecordConfiguration : IEntityTypeConfiguration<ReferralRecord>
{
    public void Configure(EntityTypeBuilder<ReferralRecord> builder)
    {
        builder.ToTable("ReferralRecords");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.TenantId, x.ReferrerClientId, x.ReferredClientId }).IsUnique();
    }
}
