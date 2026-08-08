using Booknova.Domain.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booknova.Infrastructure.Persistence.Configurations;

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("Employees");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(e => e.LastName).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Specialty).HasMaxLength(100);
        builder.Property(e => e.EmployeeType)
            .HasConversion<string>()
            .HasMaxLength(32)
            .HasDefaultValue(Booknova.Domain.Employees.Enums.EmployeeType.Employed);
        builder.Property(e => e.AvatarUrl).HasMaxLength(1000);
        builder.Property(e => e.AdvancePaymentAmount).HasPrecision(18, 2);

        builder.OwnsOne(e => e.Phone, p => p.Property(x => x.Value).HasColumnName("Phone").HasMaxLength(20));
        builder.OwnsOne(e => e.Commission, c => c.Property(x => x.Percentage).HasColumnName("CommissionPercentage").HasPrecision(5, 2));

        builder.HasMany(e => e.Schedules)
            .WithOne()
            .HasForeignKey(s => s.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(e => e.Holidays)
            .WithOne()
            .HasForeignKey(h => h.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
