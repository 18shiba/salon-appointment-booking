using Booking.Domain.Schedules;

namespace Booking.Application.Abstractions;

/// <summary>
/// Loads the schedule data the slot calculator needs, as domain entities, for several staff members at once.
/// </summary>
public interface IAvailabilityScheduleQueries
{
    /// <summary>
    /// Returns the working hours on <paramref name="dayOfWeek"/>, plus the time off and the booked slots
    /// overlapping [<paramref name="fromUtc"/>, <paramref name="toUtc"/>), for the given staff members.
    /// </summary>
    Task<StaffSchedules> GetSchedulesAsync(
        IReadOnlyCollection<Guid> staffIds,
        DayOfWeek dayOfWeek,
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken);
}

/// <summary>Working hours, time off and booked 30-minute slots for a set of staff members.</summary>
public sealed record StaffSchedules(
    IReadOnlyList<WorkingHours> WorkingHours,
    IReadOnlyList<TimeOff> TimeOff,
    IReadOnlyList<BusySlot> BusySlots)
{
    /// <summary>The slot calculator input for one staff member.</summary>
    public (List<WorkingHours> WorkingHours, List<TimeOff> TimeOff, List<DateTimeOffset> BusySlotStartsUtc) For(Guid staffId) => (
        WorkingHours.Where(w => w.StaffId == staffId).ToList(),
        TimeOff.Where(t => t.StaffId == staffId).ToList(),
        BusySlots.Where(b => b.StaffId == staffId).Select(b => b.SlotStartUtc).ToList());
}

/// <summary>A 30-minute slot already taken by an active appointment.</summary>
public sealed record BusySlot(Guid StaffId, DateTimeOffset SlotStartUtc);
