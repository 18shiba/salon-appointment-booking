using Booking.Domain.Common;
using Booking.Domain.Schedules;

namespace Booking.Domain.Availability;

/// <summary>
/// Pure slot calculation: no database, HTTP, or clock access.
/// <see cref="GetAvailableStarts"/> (availability) and <see cref="CheckStart"/> (booking) share the same rules.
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
        var context = Prepare(request);

        var starts = new SortedSet<DateTimeOffset>();
        foreach (var (workStart, workEnd) in context.Windows)
        {
            for (var start = workStart; start + context.Duration <= workEnd; start += Slot)
            {
                if (Evaluate(context, start) == SlotCheck.Available)
                {
                    starts.Add(start);
                }
            }
        }

        return [.. starts];
    }

    /// <summary>
    /// Checks whether an appointment can start at <paramref name="startUtc"/> on <see cref="SlotRequest.Date"/>,
    /// using the same rules as <see cref="GetAvailableStarts"/>, and says why not.
    /// </summary>
    public static SlotCheck CheckStart(SlotRequest request, DateTimeOffset startUtc) =>
        Evaluate(Prepare(request), startUtc.ToUniversalTime());

    private static SlotCheck Evaluate(Context context, DateTimeOffset start)
    {
        var request = context.Request;
        var end = start + context.Duration;

        if (!SlotBoundary.IsOnBoundary(start, request.SalonTimeZone))
        {
            return SlotCheck.NotOnSlotBoundary;
        }

        if (start <= request.NowUtc)
        {
            return SlotCheck.InPast;
        }

        if (start > context.LatestStart)
        {
            return SlotCheck.BeyondHorizon;
        }

        var fits = context.Windows.Any(window =>
            window.Start <= start
            && end <= window.End
            && (start - window.Start).Ticks % Slot.Ticks == 0);
        if (!fits)
        {
            return SlotCheck.OutsideWorkingHours;
        }

        if (request.TimeOff.Any(off => off.Overlaps(start, end)))
        {
            return SlotCheck.OverlapsTimeOff;
        }

        for (var i = 0; i < context.SlotsNeeded; i++)
        {
            if (context.Busy.Contains(start + (Slot * i)))
            {
                return SlotCheck.SlotTaken;
            }
        }

        return SlotCheck.Available;
    }

    private static Context Prepare(SlotRequest request)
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

        var zone = request.SalonTimeZone;
        var windows = request.WorkingHours
            .Where(h => h.DayOfWeek == request.Date.DayOfWeek)
            .Select(h => (
                Start: ToUtc(request.Date.ToDateTime(h.StartLocal), zone, preferFirstOccurrence: true),
                End: ToUtc(request.Date.ToDateTime(h.EndLocal), zone, preferFirstOccurrence: false)))
            .ToList();

        return new Context(
            request,
            TimeSpan.FromMinutes(request.DurationMinutes),
            request.DurationMinutes / SlotBoundary.SlotMinutes,
            request.NowUtc.AddDays(request.HorizonDays),
            request.BusySlotStartsUtc.ToHashSet(),
            windows);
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

    private sealed record Context(
        SlotRequest Request,
        TimeSpan Duration,
        int SlotsNeeded,
        DateTimeOffset LatestStart,
        HashSet<DateTimeOffset> Busy,
        List<(DateTimeOffset Start, DateTimeOffset End)> Windows);
}
