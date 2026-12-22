namespace Booking.Application.Common;

/// <summary>The request conflicts with the current state, e.g. the time slot is already booked. Mapped to 409.</summary>
public sealed class ConflictException(string message) : Exception(message);
