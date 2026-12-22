namespace Booking.Application.Availability;

/// <summary>A free start time (UTC) for one staff member.</summary>
public sealed record AvailableSlotDto(DateTimeOffset StartUtc, Guid StaffId);
