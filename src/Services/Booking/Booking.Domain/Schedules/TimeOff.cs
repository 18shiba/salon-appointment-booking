using Booking.Domain.Common;

namespace Booking.Domain.Schedules;

/// <summary>
/// A period when a staff member is unavailable. Stored as UTC instants;
/// the start and end must fall on the slot grid in the salon's time zone.
/// </summary>
public sealed class TimeOff
{
    public const int ReasonMaxLength = 200;

    private TimeOff()
    {
    }

    public Guid Id { get; private set; }

    public Guid StaffId { get; private set; }

    public DateTimeOffset StartUtc { get; private set; }

    public DateTimeOffset EndUtc { get; private set; }

    public string? Reason { get; private set; }

    public static TimeOff Create(Guid staffId, DateTimeOffset start, DateTimeOffset end, string? reason, TimeZoneInfo salonTimeZone)
    {
        if (staffId == Guid.Empty)
        {
            throw new DomainException("Staff id is required.");
        }

        if (start >= end)
        {
            throw new DomainException("Time off start must be before its end.");
        }

        if (!SlotBoundary.IsOnBoundary(start, salonTimeZone) || !SlotBoundary.IsOnBoundary(end, salonTimeZone))
        {
            throw new DomainException($"Time off start and end must be on a :00 or :30 boundary in the salon time zone ({salonTimeZone.Id}).");
        }

        var trimmedReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (trimmedReason is { Length: > ReasonMaxLength })
        {
            throw new DomainException($"Reason must be at most {ReasonMaxLength} characters.");
        }

        return new TimeOff
        {
            Id = Guid.NewGuid(),
            StaffId = staffId,
            StartUtc = start.ToUniversalTime(),
            EndUtc = end.ToUniversalTime(),
            Reason = trimmedReason,
        };
    }

    /// <summary>Half-open ranges: back-to-back periods (10:00–12:00 and 12:00–14:00) do not overlap.</summary>
    public bool Overlaps(DateTimeOffset start, DateTimeOffset end) => StartUtc < end && start < EndUtc;
}
