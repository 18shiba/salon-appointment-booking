using Booking.Domain.Common;
using Booking.Domain.Schedules;

namespace Booking.Domain.Availability;

/// <summary>
/// Pure slot calculation: no database, HTTP, or clock access.
/// </summary>
public static class SlotCalculator
{
    private static readonly TimeSpan Slot = TimeSpan.FromMinutes(SlotBoundary.SlotMinutes);

    /// <summary>
    /// Returns the UTC start times, in ascending order, at which an appointment of
    /// <see cref="SlotRequest.DurationMinutes"/> can start on <see cref="SlotRequest.Date"/>.
    /// A start is kept only when the whole appointment fits inside working hours, does not
    /// overlap time off, uses no busy slot, starts after "now", and starts within the horizon.
    /// </summary>
    /// <remarks>
    /// Working hours are converted from local time to UTC and then walked in 30-minute UTC steps,
    /// so DST transition days get the real elapsed hours. A local time that does not exist
    /// (spring-forward gap) maps to the first instant after the gap. A local time that occurs
    /// twice (fall-back) maps to its first occurrence for a start and its second for an end.
    /// </remarks>
    public static IReadOnlyList<DateTimeOffset> GetAvailableStarts(SlotRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.WorkingHours);
        ArgumentNullException.ThrowIfNull(request.TimeOff);
        ArgumentNullException.ThrowIfNull(request.BusySlotStartsUtc);
        ArgumentNullException.ThrowIfNull(request.SalonTimeZone);

        if (request.DurationMinutes <= 0 || request.DurationMinutes % SlotBoundary.SlotMinutes != 0)
        {
            throw new DomainException(
                $"Duration must be a positive multiple of {SlotBoundary.SlotMinutes} minutes (was {request.DurationMinutes}).");
        }

        var duration = TimeSpan.FromMinutes(request.DurationMinutes);
        var slotsNeeded = request.DurationMinutes / SlotBoundary.SlotMinutes;
        var latestStart = request.NowUtc.AddDays(request.HorizonDays);
        var busy = request.BusySlotStartsUtc.ToHashSet();
        var zone = request.SalonTimeZone;

        var starts = new SortedSet<DateTimeOffset>();
        foreach (var hours in request.WorkingHours.Where(h => h.DayOfWeek == request.Date.DayOfWeek))
        {
            var workStart = ToUtc(request.Date.ToDateTime(hours.StartLocal), zone, preferFirstOccurrence: true);
            var workEnd = ToUtc(request.Date.ToDateTime(hours.EndLocal), zone, preferFirstOccurrence: false);

            for (var start = workStart; start + duration <= workEnd; start += Slot)
            {
                var end = start + duration;

                if (start <= request.NowUtc || start > latestStart)
                {
                    continue;
                }

                if (request.TimeOff.Any(off => off.Overlaps(start, end)))
                {
                    continue;
                }

                var usesBusySlot = false;
                for (var i = 0; i < slotsNeeded && !usesBusySlot; i++)
                {
                    usesBusySlot = busy.Contains(start + (Slot * i));
                }

                if (!usesBusySlot)
                {
                    starts.Add(start);
                }
            }
        }

        return [.. starts];
    }

    /// <summary>Converts a salon-local wall-clock time to a UTC instant (offset zero).</summary>
    private static DateTimeOffset ToUtc(DateTime local, TimeZoneInfo zone, bool preferFirstOccurrence)
    {
        local = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);

        // Spring-forward gap: move to the first local minute that exists, i.e. the end of the gap.
        var guard = 0;
        while (zone.IsInvalidTime(local) && guard++ < 24 * 60)
        {
            local = local.AddMinutes(1);
        }

        TimeSpan offset;
        if (zone.IsAmbiguousTime(local))
        {
            var offsets = zone.GetAmbiguousTimeOffsets(local);
            // The larger offset is the earlier instant (the first occurrence).
            offset = preferFirstOccurrence ? offsets.Max() : offsets.Min();
        }
        else
        {
            offset = zone.GetUtcOffset(local);
        }

        return new DateTimeOffset(local, offset).ToUniversalTime();
    }
}
