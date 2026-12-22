namespace Booking.Application.Catalog;

/// <summary>
/// Booking's own view of a Catalog service: only the fields Booking needs.
/// Not shared with Catalog; it mirrors the shape of Catalog's JSON response.
/// </summary>
public sealed record CatalogService(Guid Id, string Name, int DurationMinutes, decimal Price, bool IsActive);
