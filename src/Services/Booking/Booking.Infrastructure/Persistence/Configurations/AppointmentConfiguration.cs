using Booking.Domain.Appointments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Booking.Infrastructure.Persistence.Configurations;

internal sealed class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public const string ReferenceIndexName = "IX_Appointments_Reference";

    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("Appointments");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();

        builder.Property(a => a.Reference).IsRequired().HasMaxLength(BookingReference.Length).IsUnicode(false);
        builder.HasIndex(a => a.Reference).IsUnique().HasDatabaseName(ReferenceIndexName);

        builder.Property(a => a.StaffName).IsRequired().HasMaxLength(Appointment.StaffNameMaxLength);
        builder.Property(a => a.ServiceName).IsRequired().HasMaxLength(Appointment.ServiceNameMaxLength);
        builder.Property(a => a.Price).HasPrecision(10, 2);
        builder.Property(a => a.CustomerName).IsRequired().HasMaxLength(Appointment.CustomerNameMaxLength);
        builder.Property(a => a.CustomerEmail).IsRequired().HasMaxLength(Appointment.CustomerEmailMaxLength);
        builder.Property(a => a.CustomerPhone).IsRequired().HasMaxLength(Appointment.CustomerPhoneMaxLength);
        builder.Property(a => a.Status).HasConversion<string>().HasMaxLength(20).IsUnicode(false);
        builder.Property(a => a.RowVersion).IsRowVersion();

        builder.HasMany(a => a.Slots)
            .WithOne()
            .HasForeignKey(s => s.AppointmentId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(a => a.Slots).UsePropertyAccessMode(PropertyAccessMode.Field);

        // Admin day view (T14): appointments for a staff member in a time range.
        builder.HasIndex(a => new { a.StaffId, a.StartUtc });
    }
}
