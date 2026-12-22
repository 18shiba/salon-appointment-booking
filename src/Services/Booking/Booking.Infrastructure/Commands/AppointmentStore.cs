using Booking.Application.Abstractions;
using Booking.Domain.Appointments;
using Booking.Infrastructure.Persistence;
using Booking.Infrastructure.Persistence.Configurations;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Booking.Infrastructure.Commands;

internal sealed class AppointmentStore(BookingDbContext db) : IAppointmentStore
{
    // SQL Server: 2601 = duplicate key in a unique index, 2627 = unique constraint violation.
    private static readonly int[] UniqueViolationNumbers = [2601, 2627];

    public async Task<AppointmentSaveResult> AddAsync(Appointment appointment, CancellationToken cancellationToken)
    {
        db.Appointments.Add(appointment);
        try
        {
            // One SaveChanges = one transaction: the appointment and all its slot rows, or nothing.
            await db.SaveChangesAsync(cancellationToken);
            return AppointmentSaveResult.Saved;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql && UniqueViolationNumbers.Contains(sql.Number))
        {
            db.ChangeTracker.Clear();

            if (sql.Message.Contains(AppointmentSlotConfiguration.StaffSlotIndexName, StringComparison.Ordinal))
            {
                return AppointmentSaveResult.SlotTaken;
            }

            if (sql.Message.Contains(AppointmentConfiguration.ReferenceIndexName, StringComparison.Ordinal))
            {
                return AppointmentSaveResult.ReferenceTaken;
            }

            throw;
        }
    }
}
