using Booking.Domain.Appointments;

namespace Booking.Application.Abstractions;

public interface IAppointmentStore
{
    /// <summary>
    /// Saves the appointment and its slot rows in one transaction. A unique-index violation is reported
    /// instead of thrown: on the slot index the time is taken, on the reference index the reference is.
    /// </summary>
    Task<AppointmentSaveResult> AddAsync(Appointment appointment, CancellationToken cancellationToken);
}

public enum AppointmentSaveResult
{
    Saved,
    SlotTaken,
    ReferenceTaken,
}
