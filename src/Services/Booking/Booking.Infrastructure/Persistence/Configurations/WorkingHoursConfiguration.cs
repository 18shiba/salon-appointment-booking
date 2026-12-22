using Booking.Domain.Schedules;
using Booking.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booking.Infrastructure.Persistence.Configurations;

internal sealed class WorkingHoursConfiguration : IEntityTypeConfiguration<WorkingHours>
{
    public void Configure(EntityTypeBuilder<WorkingHours> builder)
    {
        builder.ToTable("WorkingHours");
        builder.HasKey(w => w.Id);
        builder.Property(w => w.Id).ValueGeneratedNever();
        builder.Property(w => w.StaffId).IsRequired();
        builder.Property(w => w.DayOfWeek).IsRequired();
        builder.Property(w => w.StartLocal).HasColumnType("time(0)").IsRequired();
        builder.Property(w => w.EndLocal).HasColumnType("time(0)").IsRequired();

        // v1: at most one range per staff member and weekday.
        builder.HasIndex(w => new { w.StaffId, w.DayOfWeek }).IsUnique();

        builder.HasData(BookingSeedData.WorkingHours());
    }
}
