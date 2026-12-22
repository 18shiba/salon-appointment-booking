using Booking.Domain.Schedules;

namespace Booking.Domain.Availability;

/// <summary>
/// Everything the slot calculator needs for one staff member on one local salon date.
/// The caller passes only that staff member's working hours, time off, and busy slots.
/// </summary>
/// <param name="Date">The salon-local date to calculate.</param>
/// <param name="DurationMinutes">Service duration; a positive multiple of 30.</param>
/// <param name="WorkingHours">The staff member's weekly pattern (days not listed are days off).</param>
/// <param name="TimeOff">The staff member's time off.</param>
/// <param name="BusySlotStartsUtc">Starts of 30-minute slots already taken by appointments.</param>
/// <param name="NowUtc">The current instant; slots must start strictly after it.</param>
/// <param name="HorizonDays">Slots must start no later than <c>NowUtc + HorizonDays</c>.</param>
/// <param name="SalonTimeZone">The salon's time zone, used to read the local working hours.</param>
public sealed record SlotRequest(
    DateOnly Date,
    int DurationMinutes,
    IReadOnlyCollection<WorkingHours> WorkingHours,
    IReadOnlyCollection<TimeOff> TimeOff,
    IReadOnlyCollection<DateTimeOffset> BusySlotStartsUtc,
    DateTimeOffset NowUtc,
    int HorizonDays,
    TimeZoneInfo SalonTimeZone);
