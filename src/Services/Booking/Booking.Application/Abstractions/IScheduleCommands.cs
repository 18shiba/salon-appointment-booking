using Booking.Application.Schedules;

namespace Booking.Application.Abstractions;

public interface IScheduleCommands
{
    /// <summary>Replaces the weekly pattern and returns it ordered Monday to Sunday.</summary>
    Task<IReadOnlyList<WorkingHoursDto>> SetWorkingHoursAsync(Guid staffId, SetWorkingHoursRequest request, CancellationToken cancellationToken);

    /// <summary>Adds time off. Throws a domain exception if it overlaps existing time off.</summary>
    Task<TimeOffDto> CreateTimeOffAsync(Guid staffId, CreateTimeOffRequest request, CancellationToken cancellationToken);

    /// <summary>Returns false if no such time off exists for this staff member.</summary>
    Task<bool> DeleteTimeOffAsync(Guid staffId, Guid timeOffId, CancellationToken cancellationToken);
}
