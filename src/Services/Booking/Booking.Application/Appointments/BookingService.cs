using Booking.Application.Abstractions;
using Booking.Application.Catalog;
using Booking.Application.Common;
using Booking.Application.Options;
using Booking.Domain.Appointments;
using Booking.Domain.Availability;
using Booking.Domain.Common;
using Microsoft.Extensions.Options;

namespace Booking.Application.Appointments;

/// <summary>Books appointments: Catalog checks, scheduling rules, then an insert guarded by the database.</summary>
public sealed class BookingService(
    ICatalogClient catalog,
    IAvailabilityScheduleQueries schedules,
    IAppointmentStore store,
    TimeProvider timeProvider,
    IOptions<SalonOptions> salonOptions,
    IOptions<BookingOptions> bookingOptions)
{
    private const int MaxReferenceAttempts = 3;

    /// <exception cref="DomainException">A business rule is violated, or the service/staff member doesn't exist (422).</exception>
    /// <exception cref="ConflictException">The time is already booked (409).</exception>
    public async Task<AppointmentDto> BookAsync(CreateAppointmentRequest request, CancellationToken cancellationToken)
    {
        // Request validation guarantees these values.
        var serviceId = request.ServiceId!.Value;
        var staffId = request.StaffId!.Value;
        var startUtc = request.StartUtc!.Value.ToUniversalTime();

        // Unknown ids in the body are rule violations (422), not missing resources.
        var service = await catalog.GetServiceAsync(serviceId, cancellationToken)
            ?? throw new DomainException($"Service '{serviceId}' does not exist.");
        CatalogRules.EnsureBookable(service);

        var staff = await catalog.GetStaffAsync(staffId, cancellationToken)
            ?? throw new DomainException($"Staff member '{staffId}' does not exist.");
        CatalogRules.EnsureCanPerform(staff, service);

        var zone = TimeZoneInfo.FindSystemTimeZoneById(salonOptions.Value.TimeZone);
        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(startUtc, zone).DateTime);
        var dayStartUtc = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var data = await schedules.GetSchedulesAsync(
            [staffId], date.DayOfWeek, dayStartUtc.AddDays(-1), dayStartUtc.AddDays(2), cancellationToken);

        var nowUtc = timeProvider.GetUtcNow();
        var (workingHours, timeOff, busy) = data.For(staffId);
        var slotRequest = new SlotRequest(
            date, service.DurationMinutes, workingHours, timeOff, busy, nowUtc, bookingOptions.Value.HorizonDays, zone);

        switch (SlotCalculator.CheckStart(slotRequest, startUtc))
        {
            case SlotCheck.Available:
                break;
            case SlotCheck.SlotTaken:
                throw TimeTaken();
            case var reason:
                throw new DomainException(Describe(reason, bookingOptions.Value.HorizonDays));
        }

        for (var attempt = 1; attempt <= MaxReferenceAttempts; attempt++)
        {
            var appointment = Appointment.Book(
                BookingReference.Generate(),
                staff.Id,
                staff.DisplayName,
                service.Id,
                service.Name,
                service.DurationMinutes,
                service.Price,
                request.CustomerName!,
                request.CustomerEmail!,
                request.CustomerPhone!,
                startUtc,
                nowUtc);

            switch (await store.AddAsync(appointment, cancellationToken))
            {
                case AppointmentSaveResult.Saved:
                    return AppointmentDto.From(appointment);
                case AppointmentSaveResult.SlotTaken:
                    // Someone else booked an overlapping time between our check and our insert.
                    throw TimeTaken();
                case AppointmentSaveResult.ReferenceTaken:
                    continue;
            }
        }

        throw new InvalidOperationException($"Could not generate a unique booking reference in {MaxReferenceAttempts} attempts.");
    }

    private static ConflictException TimeTaken() =>
        new("This time is no longer available. Please choose another slot.");

    private static string Describe(SlotCheck reason, int horizonDays) => reason switch
    {
        SlotCheck.NotOnSlotBoundary => "Appointments must start on a :00 or :30 boundary in the salon's time zone.",
        SlotCheck.InPast => "Appointments can't start in the past.",
        SlotCheck.BeyondHorizon => $"Appointments can be booked at most {horizonDays} days ahead.",
        SlotCheck.OutsideWorkingHours => "The appointment must fit entirely within the staff member's working hours.",
        SlotCheck.OverlapsTimeOff => "The staff member is not available at this time (time off).",
        _ => $"The appointment can't be booked ({reason}).",
    };
}
