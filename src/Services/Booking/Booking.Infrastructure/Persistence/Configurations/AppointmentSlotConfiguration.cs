using Booking.Domain.Appointments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booking.Infrastructure.Persistence.Configurations;

internal sealed class AppointmentSlotConfiguration : IEntityTypeConfiguration<AppointmentSlot>
{
    public const string StaffSlotIndexName = "IX_AppointmentSlots_StaffId_SlotStartUtc";

    public void Configure(EntityTypeBuilder<AppointmentSlot> builder)
    {
        builder.ToTable("AppointmentSlots");
        builder.HasKey(s => new { s.AppointmentId, s.SlotStartUtc });

        // The double-booking guard: a staff member's 30-minute slot can belong to one active appointment only.
        builder.HasIndex(s => new { s.StaffId, s.SlotStartUtc }).IsUnique().HasDatabaseName(StaffSlotIndexName);
    }
}
