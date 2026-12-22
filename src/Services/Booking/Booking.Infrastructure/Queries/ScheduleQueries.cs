using Booking.Application.Abstractions;
using Booking.Application.Schedules;
using Booking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Booking.Infrastructure.Queries;

internal sealed class ScheduleQueries(BookingDbContext db) : IScheduleQueries
{
    public async Task<IReadOnlyList<WorkingHoursDto>> GetWorkingHoursAsync(Guid staffId, CancellationToken cancellationToken)
    {
        var rows = await db.WorkingHours
            .AsNoTracking()
            .Where(w => w.StaffId == staffId)
            .Select(w => new WorkingHoursDto(w.DayOfWeek, w.StartLocal, w.EndLocal))
            .ToListAsync(cancellationToken);

        return rows.OrderBy(w => MondayFirst(w.DayOfWeek)).ToList();
    }

    public async Task<IReadOnlyList<TimeOffDto>> GetTimeOffAsync(
        Guid staffId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        CancellationToken cancellationToken)
    {
        var query = db.TimeOff.AsNoTracking().Where(t => t.StaffId == staffId);

        // Overlap with [from, to): ends after "from" and starts before "to".
        if (from is { } fromValue)
        {
            query = query.Where(t => t.EndUtc > fromValue);
        }

        if (to is { } toValue)
        {
            query = query.Where(t => t.StartUtc < toValue);
        }

        return await query
            .OrderBy(t => t.StartUtc)
            .Select(t => new TimeOffDto(t.Id, t.StaffId, t.StartUtc, t.EndUtc, t.Reason))
            .ToListAsync(cancellationToken);
    }

    internal static int MondayFirst(DayOfWeek day) => ((int)day + 6) % 7;
}
