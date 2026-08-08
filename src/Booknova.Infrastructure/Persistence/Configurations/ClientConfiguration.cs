using Booknova.Domain.Clients;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations;

public class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> builder)
    {
        builder.ToTable("Clients");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(c => c.LastName).HasMaxLength(100).IsRequired();
        builder.Property(c => c.AvatarUrl).HasMaxLength(1000);
        builder.Property(c => c.BlacklistReason).HasMaxLength(500);
        builder.Property(c => c.VipLevel).HasConversion<string>().HasMaxLength(20);

        builder.OwnsOne(c => c.Email, e =>
        {
            e.Property(x => x.Value).HasColumnName("Email").HasMaxLength(256);
            e.HasIndex(x => x.Value);
        });
        builder.OwnsOne(c => c.Phone, p => p.Property(x => x.Value).HasColumnName("Phone").HasMaxLength(20));

        builder.HasIndex(c => c.TenantId);

        builder.HasMany(c => c.Notes)
            .WithOne()
            .HasForeignKey(n => n.ClientId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(c => c.Preferences)
            .WithOne()
            .HasForeignKey(p => p.ClientId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
