namespace Booking.Domain.Schedules;

/// <summary>
/// Slots are 30 minutes long and start at :00 and :30 in the salon's local time.
/// </summary>
public static class SlotBoundary
{
    public const int SlotMinutes = 30;

    public static bool IsOnBoundary(TimeOnly localTime) =>
        localTime.Minute % SlotMinutes == 0 && localTime.Ticks % TimeSpan.TicksPerMinute == 0;

    /// <summary>Checks <paramref name="instant"/> against the slot grid in <paramref name="salonTimeZone"/>.</summary>
    public static bool IsOnBoundary(DateTimeOffset instant, TimeZoneInfo salonTimeZone) =>
        IsOnBoundary(TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, salonTimeZone).DateTime));
}
