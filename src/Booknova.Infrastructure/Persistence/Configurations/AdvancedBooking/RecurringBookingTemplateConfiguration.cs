using Booknova.Domain.AdvancedBooking;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations.AdvancedBooking;

public class RecurringBookingTemplateConfiguration : IEntityTypeConfiguration<RecurringBookingTemplate>
{
    public void Configure(EntityTypeBuilder<RecurringBookingTemplate> builder)
    {
        builder.ToTable("RecurringBookingTemplates");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.DayOfWeek).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.StartTime).HasConversion(v => v.ToTimeSpan(), v => TimeOnly.FromTimeSpan(v));
    }
}
