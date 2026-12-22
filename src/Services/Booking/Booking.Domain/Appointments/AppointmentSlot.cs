namespace Booking.Domain.Appointments;

/// <summary>
/// One 30-minute block taken by an appointment. The database's unique index on
/// (StaffId, SlotStartUtc) is what prevents double-booking.
/// </summary>
public sealed class AppointmentSlot
{
    private AppointmentSlot()
    {
    }

    internal AppointmentSlot(Guid appointmentId, Guid staffId, DateTimeOffset slotStartUtc)
    {
        AppointmentId = appointmentId;
        StaffId = staffId;
        SlotStartUtc = slotStartUtc;
    }

    public Guid AppointmentId { get; private set; }

    public Guid StaffId { get; private set; }

    public DateTimeOffset SlotStartUtc { get; private set; }
}
