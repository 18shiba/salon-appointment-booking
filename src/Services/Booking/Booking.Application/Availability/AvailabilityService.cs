using Booking.Application.Abstractions;
using Booking.Application.Catalog;
using Booking.Application.Common;
using Booking.Application.Options;
using Booking.Domain.Availability;
using Booking.Domain.Common;
using Microsoft.Extensions.Options;

namespace Booking.Application.Availability;

/// <summary>
/// Combines Catalog data, staff schedules, booked slots and the slot calculator into the availability for one service and date.
/// </summary>
public sealed class AvailabilityService(
    ICatalogClient catalog,
    IAvailabilityScheduleQueries schedules,
    TimeProvider timeProvider,
    IOptions<SalonOptions> salonOptions,
    IOptions<BookingOptions> bookingOptions)
{
    /// <summary>
    /// Free start times for <paramref name="serviceId"/> on the salon-local <paramref name="date"/>,
    /// for one staff member or, when <paramref name="staffId"/> is null, every active staff member who performs it.
    /// Ordered by start time, then staff id. Past dates and dates beyond the horizon give an empty list.
    /// </summary>
    /// <exception cref="NotFoundException">The service or the staff member doesn't exist (404).</exception>
    /// <exception cref="DomainException">The service or staff member is inactive, or the staff member doesn't perform the service (422).</exception>
    public async Task<IReadOnlyList<AvailableSlotDto>> GetAvailabilityAsync(
        Guid serviceId,
        DateOnly date,
        Guid? staffId,
        CancellationToken cancellationToken)
    {
        var service = await catalog.GetServiceAsync(serviceId, cancellationToken)
            ?? throw new NotFoundException($"Service '{serviceId}' was not found.");
        CatalogRules.EnsureBookable(service);

        List<Guid> staffIds;
        if (staffId is { } id)
        {
            var staff = await catalog.GetStaffAsync(id, cancellationToken)
                ?? throw new NotFoundException($"Staff member '{id}' was not found.");
            CatalogRules.EnsureCanPerform(staff, service);
            staffIds = [staff.Id];
        }
        else
        {
            staffIds = (await catalog.GetStaffForServiceAsync(serviceId, cancellationToken))
                .Where(s => s.IsActive && s.ServiceIds.Contains(serviceId))
                .Select(s => s.Id)
                .Distinct()
                .ToList();
        }

        if (staffIds.Count == 0)
        {
            return [];
        }

        // A one-day margin on each side covers every UTC offset; the calculator does the exact checks.
        var dayStartUtc = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var data = await schedules.GetSchedulesAsync(
            staffIds, date.DayOfWeek, dayStartUtc.AddDays(-1), dayStartUtc.AddDays(2), cancellationToken);

        var zone = TimeZoneInfo.FindSystemTimeZoneById(salonOptions.Value.TimeZone);
        var nowUtc = timeProvider.GetUtcNow();
        var horizonDays = bookingOptions.Value.HorizonDays;

        var slots = new List<AvailableSlotDto>();
        foreach (var currentStaffId in staffIds)
        {
            var (workingHours, timeOff, busy) = data.For(currentStaffId);
            var request = new SlotRequest(date, service.DurationMinutes, workingHours, timeOff, busy, nowUtc, horizonDays, zone);

            slots.AddRange(SlotCalculator.GetAvailableStarts(request).Select(start => new AvailableSlotDto(start, currentStaffId)));
        }

        return [.. slots.OrderBy(s => s.StartUtc).ThenBy(s => s.StaffId)];
    }
}
