using Booking.Application.Abstractions;
using Booking.Application.Options;
using Booking.Application.Schedules;
using Booking.Domain.Common;
using Booking.Domain.Schedules;
using Booking.Infrastructure.Persistence;
using Booking.Infrastructure.Queries;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Booking.Infrastructure.Commands;

internal sealed class ScheduleCommands(BookingDbContext db, IOptions<SalonOptions> salonOptions) : IScheduleCommands
{
    private readonly TimeZoneInfo _salonTimeZone = TimeZoneInfo.FindSystemTimeZoneById(salonOptions.Value.TimeZone);

    public async Task<IReadOnlyList<WorkingHoursDto>> SetWorkingHoursAsync(
        Guid staffId,
        SetWorkingHoursRequest request,
        CancellationToken cancellationToken)
    {
        // Request validation guarantees non-null values; the domain checks the rules.
        var pattern = WorkingHours.CreateWeeklyPattern(
            staffId,
            request.Days!.Select(d => (d.DayOfWeek!.Value, d.Start!.Value, d.End!.Value)));

        // Replace the whole pattern in one SaveChanges (one transaction).
        var existing = await db.WorkingHours.Where(w => w.StaffId == staffId).ToListAsync(cancellationToken);
        db.WorkingHours.RemoveRange(existing);
        db.WorkingHours.AddRange(pattern);
        await db.SaveChangesAsync(cancellationToken);

        return pattern
            .OrderBy(w => ScheduleQueries.MondayFirst(w.DayOfWeek))
            .Select(w => new WorkingHoursDto(w.DayOfWeek, w.StartLocal, w.EndLocal))
            .ToList();
    }

    public async Task<TimeOffDto> CreateTimeOffAsync(Guid staffId, CreateTimeOffRequest request, CancellationToken cancellationToken)
    {
        var timeOff = TimeOff.Create(staffId, request.StartUtc!.Value, request.EndUtc!.Value, request.Reason, _salonTimeZone);

        var overlaps = await db.TimeOff.AnyAsync(
            t => t.StaffId == staffId && t.StartUtc < timeOff.EndUtc && timeOff.StartUtc < t.EndUtc,
            cancellationToken);
        if (overlaps)
        {
            throw new DomainException("This time off overlaps existing time off for the staff member.");
        }

        db.TimeOff.Add(timeOff);
        await db.SaveChangesAsync(cancellationToken);

        return new TimeOffDto(timeOff.Id, timeOff.StaffId, timeOff.StartUtc, timeOff.EndUtc, timeOff.Reason);
    }

    public async Task<bool> DeleteTimeOffAsync(Guid staffId, Guid timeOffId, CancellationToken cancellationToken) =>
        await db.TimeOff
            .Where(t => t.Id == timeOffId && t.StaffId == staffId)
            .ExecuteDeleteAsync(cancellationToken) > 0;
}
