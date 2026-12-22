namespace Booking.Application.Catalog;

/// <summary>
/// Booking's own view of a Catalog staff member, with the ids of the (active) services they perform.
/// </summary>
public sealed record CatalogStaff(Guid Id, string DisplayName, bool IsActive, IReadOnlyList<Guid> ServiceIds);
