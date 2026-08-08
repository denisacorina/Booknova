using Booknova.Domain.Packages;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations;

public class PackageFreezePeriodConfiguration : IEntityTypeConfiguration<PackageFreezePeriod>
{
    public void Configure(EntityTypeBuilder<PackageFreezePeriod> builder)
    {
        builder.ToTable("PackageFreezePeriods");
        builder.HasKey(f => f.Id);
        builder.Property(f => f.Reason).HasMaxLength(300);
        builder.HasIndex(f => new { f.ClientPackageId, f.TenantId });
    }
}

