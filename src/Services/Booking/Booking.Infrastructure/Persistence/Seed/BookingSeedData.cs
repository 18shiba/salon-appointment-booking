using Booking.Domain.Schedules;

namespace Booking.Infrastructure.Persistence.Seed;

/// <summary>
/// Fictional weekly working hours for the Catalog seed staff. Booking refers to staff by id only,
/// so the ids are repeated here (they match <c>CatalogSeedData.StaffIds</c>).
/// Everyone works 10:00–19:00 salon time, six days a week, with a different day off.
/// </summary>
public static class BookingSeedData
{
    public static class StaffIds
    {
        public static readonly Guid AveryLane = new("b1000000-0000-4000-8000-000000000001");
        public static readonly Guid RowanHale = new("b1000000-0000-4000-8000-000000000002");
        public static readonly Guid NilaFerris = new("b1000000-0000-4000-8000-000000000003");
        public static readonly Guid KaiMonroe = new("b1000000-0000-4000-8000-000000000004");
    }

    public static readonly TimeOnly OpeningTime = new(10, 0);
    public static readonly TimeOnly ClosingTime = new(19, 0);

    /// <summary>Each seed staff member's day off. The order is fixed so the seed row ids never change.</summary>
    public static readonly IReadOnlyList<(Guid StaffId, DayOfWeek DayOff)> DaysOff =
    [
        (StaffIds.AveryLane, DayOfWeek.Sunday),
        (StaffIds.RowanHale, DayOfWeek.Monday),
        (StaffIds.NilaFerris, DayOfWeek.Tuesday),
        (StaffIds.KaiMonroe, DayOfWeek.Wednesday),
    ];

    /// <summary>24 rows with stable ids c1000000-0000-4000-8000-0000000000NN (01–24).</summary>
    public static IReadOnlyList<WorkingHours> WorkingHours()
    {
        var rows = new List<WorkingHours>();
        var number = 0;
        foreach (var (staffId, dayOff) in DaysOff)
        {
            foreach (var day in Enum.GetValues<DayOfWeek>().Where(d => d != dayOff))
            {
                number++;
                var id = new Guid($"c1000000-0000-4000-8000-{number:D12}");
                rows.Add(Domain.Schedules.WorkingHours.Create(id, staffId, day, OpeningTime, ClosingTime));
            }
        }

        return rows;
    }
}
