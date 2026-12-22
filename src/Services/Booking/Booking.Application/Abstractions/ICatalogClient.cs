using Booking.Application.Catalog;

namespace Booking.Application.Abstractions;

/// <summary>
/// Reads services and staff from the Catalog API. Inactive items are returned as-is (with <c>IsActive</c>);
/// callers decide what to do with them.
/// </summary>
/// <remarks>Any failure other than 404 throws <see cref="Common.CatalogUnavailableException"/>.</remarks>
public interface ICatalogClient
{
    /// <summary>Returns null if the service doesn't exist.</summary>
    Task<CatalogService?> GetServiceAsync(Guid serviceId, CancellationToken cancellationToken);

    /// <summary>Returns null if the staff member doesn't exist.</summary>
    Task<CatalogStaff?> GetStaffAsync(Guid staffId, CancellationToken cancellationToken);

    /// <summary>Active staff members who perform the service. Empty if none (or the service is unknown).</summary>
    Task<IReadOnlyList<CatalogStaff>> GetStaffForServiceAsync(Guid serviceId, CancellationToken cancellationToken);
}
