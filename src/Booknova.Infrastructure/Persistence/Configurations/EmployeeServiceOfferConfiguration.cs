using Booknova.Domain.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations
{
    public class EmployeeServiceOfferConfiguration : IEntityTypeConfiguration<EmployeeServiceOffer>
    {
        public void Configure(EntityTypeBuilder<EmployeeServiceOffer> builder)
        {
            builder.ToTable("EmployeeServiceOffers");

            builder.HasKey(x => x.Id);

            builder.Property(x => x.BasePrice).HasColumnType("numeric(10,2)").IsRequired();
            builder.Property(x => x.EffectivePrice).HasColumnType("numeric(10,2)");
            builder.Property(x => x.DurationMinutes).IsRequired();
            builder.Property(x => x.Active).IsRequired();

            builder.HasIndex(x => new { x.SalonId, x.ServiceId });
            builder.HasIndex(x => new { x.EmployeeId, x.ServiceId });

            // Tenant filter handled globally in AppDbContext
        }
    }
}
