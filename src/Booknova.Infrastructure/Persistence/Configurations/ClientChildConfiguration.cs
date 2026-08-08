using Booknova.Domain.Clients;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations;

public class ClientNoteConfiguration : IEntityTypeConfiguration<ClientNote>
{
    public void Configure(EntityTypeBuilder<ClientNote> builder)
    {
        builder.ToTable("ClientNotes");
        builder.HasKey(n => n.Id);

        builder.Property(n => n.Content).HasMaxLength(2000).IsRequired();
        builder.HasIndex(n => n.ClientId);
        builder.HasIndex(n => n.TenantId);
    }
}

public class ClientPreferenceConfiguration : IEntityTypeConfiguration<ClientPreference>
{
    public void Configure(EntityTypeBuilder<ClientPreference> builder)
    {
        builder.ToTable("ClientPreferences");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Key).HasMaxLength(100).IsRequired();
        builder.Property(p => p.Value).HasMaxLength(500).IsRequired();
        builder.HasIndex(p => new { p.ClientId, p.Key }).IsUnique();
        builder.HasIndex(p => p.TenantId);
    }
}
