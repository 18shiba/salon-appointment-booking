namespace Booking.Application.Common;

/// <summary>
/// The Catalog API could not answer (after retries), answered with an unexpected status,
/// or returned an unreadable body. The Booking API turns this into a 503.
/// </summary>
public sealed class CatalogUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
