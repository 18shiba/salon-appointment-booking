using Booking.Domain.Schedules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booking.Infrastructure.Persistence.Configurations;

internal sealed class TimeOffConfiguration : IEntityTypeConfiguration<TimeOff>
{
    public void Configure(EntityTypeBuilder<TimeOff> builder)
    {
        builder.ToTable("TimeOff");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.StaffId).IsRequired();
        builder.Property(t => t.StartUtc).IsRequired();
        builder.Property(t => t.EndUtc).IsRequired();
        builder.Property(t => t.Reason).HasMaxLength(TimeOff.ReasonMaxLength);

        // Supports "time off for a staff member in a range" (listing, overlap checks, availability).
        builder.HasIndex(t => new { t.StaffId, t.StartUtc });
    }
}
