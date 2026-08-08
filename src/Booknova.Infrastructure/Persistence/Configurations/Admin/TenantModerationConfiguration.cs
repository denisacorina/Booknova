using Booknova.Domain.Admin;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations.Admin;

public class TenantModerationConfiguration : IEntityTypeConfiguration<TenantModeration>
{
    public void Configure(EntityTypeBuilder<TenantModeration> builder)
    {
        builder.ToTable("TenantModerations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Reason).HasMaxLength(500);
        builder.HasIndex(x => x.TenantId).IsUnique();
    }
}
