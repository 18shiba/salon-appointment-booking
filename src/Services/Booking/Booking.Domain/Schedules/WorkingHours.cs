using Booking.Domain.Common;

namespace Booking.Domain.Schedules;

/// <summary>
/// A staff member's working hours on one weekday, in the salon's local time.
/// In v1 there is at most one range per staff member and weekday.
/// </summary>
public sealed class WorkingHours
{
    private WorkingHours()
    {
    }

    public Guid Id { get; private set; }

    public Guid StaffId { get; private set; }

    public DayOfWeek DayOfWeek { get; private set; }

    public TimeOnly StartLocal { get; private set; }

    public TimeOnly EndLocal { get; private set; }

    public static WorkingHours Create(Guid staffId, DayOfWeek dayOfWeek, TimeOnly startLocal, TimeOnly endLocal) =>
        Create(Guid.NewGuid(), staffId, dayOfWeek, startLocal, endLocal);

    /// <summary>Creates a row with a known id (used for seed data).</summary>
    public static WorkingHours Create(Guid id, Guid staffId, DayOfWeek dayOfWeek, TimeOnly startLocal, TimeOnly endLocal)
    {
        if (staffId == Guid.Empty)
        {
            throw new DomainException("Staff id is required.");
        }

        if (!Enum.IsDefined(dayOfWeek))
        {
            throw new DomainException($"'{(int)dayOfWeek}' is not a valid day of the week.");
        }

        if (startLocal >= endLocal)
        {
            throw new DomainException($"{dayOfWeek}: start ({startLocal:HH\\:mm}) must be before end ({endLocal:HH\\:mm}).");
        }

        if (!SlotBoundary.IsOnBoundary(startLocal) || !SlotBoundary.IsOnBoundary(endLocal))
        {
            throw new DomainException($"{dayOfWeek}: start and end must be on a :00 or :30 boundary.");
        }

        return new WorkingHours
        {
            Id = id,
            StaffId = staffId,
            DayOfWeek = dayOfWeek,
            StartLocal = startLocal,
            EndLocal = endLocal,
        };
    }

    /// <summary>
    /// Builds a full weekly pattern. Days that are not listed are days off.
    /// Listing the same weekday twice is rejected.
    /// </summary>
    public static IReadOnlyList<WorkingHours> CreateWeeklyPattern(
        Guid staffId,
        IEnumerable<(DayOfWeek DayOfWeek, TimeOnly StartLocal, TimeOnly EndLocal)> days)
    {
        var pattern = new List<WorkingHours>();
        foreach (var (dayOfWeek, start, end) in days)
        {
            if (pattern.Any(existing => existing.DayOfWeek == dayOfWeek))
            {
                throw new DomainException($"{dayOfWeek} is listed more than once.");
            }

            pattern.Add(Create(staffId, dayOfWeek, start, end));
        }

        return pattern;
    }
}
