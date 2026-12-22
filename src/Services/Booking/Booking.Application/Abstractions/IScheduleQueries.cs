using Booking.Application.Schedules;

namespace Booking.Application.Abstractions;

public interface IScheduleQueries
{
    /// <summary>The weekly pattern ordered Monday to Sunday. Empty if none is set.</summary>
    Task<IReadOnlyList<WorkingHoursDto>> GetWorkingHoursAsync(Guid staffId, CancellationToken cancellationToken);

    /// <summary>Time off overlapping [from, to), ordered by start. Either bound may be null.</summary>
    Task<IReadOnlyList<TimeOffDto>> GetTimeOffAsync(Guid staffId, DateTimeOffset? from, DateTimeOffset? to, CancellationToken cancellationToken);
}
