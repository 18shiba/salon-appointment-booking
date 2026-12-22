namespace Booking.Application.Common;

/// <summary>A referenced resource (e.g. a Catalog service or staff member) does not exist. Mapped to 404.</summary>
public sealed class NotFoundException(string message) : Exception(message);
