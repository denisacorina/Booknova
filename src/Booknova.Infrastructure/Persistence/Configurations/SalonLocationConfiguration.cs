using Booknova.Domain.Salons;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations;

public class SalonLocationConfiguration : IEntityTypeConfiguration<SalonLocation>
{
    public void Configure(EntityTypeBuilder<SalonLocation> builder)
    {
        builder.ToTable("SalonLocations");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.Name).HasMaxLength(200).IsRequired();
        builder.Property(l => l.Latitude).HasPrecision(9, 6);
        builder.Property(l => l.Longitude).HasPrecision(9, 6);

        builder.OwnsOne(l => l.Address, a =>
        {
            a.Property(x => x.Street).HasColumnName("Street").HasMaxLength(300);
            a.Property(x => x.City).HasColumnName("City").HasMaxLength(100);
            a.Property(x => x.Country).HasColumnName("Country").HasMaxLength(100);
            a.Property(x => x.PostalCode).HasColumnName("PostalCode").HasMaxLength(20);
        });

        builder.HasMany(l => l.WorkingHours)
            .WithOne()
            .HasForeignKey(w => w.LocationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class WorkingHoursConfiguration : IEntityTypeConfiguration<WorkingHours>
{
    public void Configure(EntityTypeBuilder<WorkingHours> builder)
    {
        builder.ToTable("WorkingHours");
        builder.HasKey(w => w.Id);

        builder.Property(w => w.Day).HasConversion<int>();
        builder.Property(w => w.OpensAt).HasColumnType("time");
        builder.Property(w => w.ClosesAt).HasColumnType("time");
    }
}
