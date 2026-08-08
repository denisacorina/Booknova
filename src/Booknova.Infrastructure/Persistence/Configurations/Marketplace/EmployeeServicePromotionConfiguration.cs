using Booknova.Domain.Marketplace;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations.Marketplace;

public class EmployeeServicePromotionConfiguration : IEntityTypeConfiguration<EmployeeServicePromotion>
{
    public void Configure(EntityTypeBuilder<EmployeeServicePromotion> builder)
    {
        builder.ToTable("EmployeeServicePromotions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.DiscountPercent).HasPrecision(5, 2);
        builder.HasIndex(x => new { x.TenantId, x.EmployeeId, x.ServiceId, x.StartsAt, x.EndsAt });
    }
}
