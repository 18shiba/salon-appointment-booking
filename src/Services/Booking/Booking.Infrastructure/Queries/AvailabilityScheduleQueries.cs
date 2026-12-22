using Booking.Application.Abstractions;
using Booking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Booking.Infrastructure.Queries;

internal sealed class AvailabilityScheduleQueries(BookingDbContext db) : IAvailabilityScheduleQueries
{
    public async Task<StaffSchedules> GetSchedulesAsync(
        IReadOnlyCollection<Guid> staffIds,
        DayOfWeek dayOfWeek,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken)
    {
        var workingHours = await db.WorkingHours
            .AsNoTracking()
            .Where(w => staffIds.Contains(w.StaffId) && w.DayOfWeek == dayOfWeek)
            .ToListAsync(cancellationToken);

        // Overlap with [fromUtc, toUtc).
        var timeOff = await db.TimeOff
            .AsNoTracking()
            .Where(t => staffIds.Contains(t.StaffId) && t.EndUtc > fromUtc && t.StartUtc < toUtc)
            .ToListAsync(cancellationToken);

        // Slot rows exist only for active appointments (cancelling deletes them).
        var busySlots = await db.AppointmentSlots
            .AsNoTracking()
            .Where(s => staffIds.Contains(s.StaffId) && s.SlotStartUtc >= fromUtc && s.SlotStartUtc < toUtc)
            .Select(s => new BusySlot(s.StaffId, s.SlotStartUtc))
            .ToListAsync(cancellationToken);

        return new StaffSchedules(workingHours, timeOff, busySlots);
    }
}
