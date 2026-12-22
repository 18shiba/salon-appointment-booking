namespace Booking.Application.Schedules;

public sealed record TimeOffDto(Guid Id, Guid StaffId, DateTimeOffset StartUtc, DateTimeOffset EndUtc, string? Reason);
