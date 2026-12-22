using Catalog.Application.Services;
using Catalog.Application.Staff;

namespace Catalog.Application.Abstractions;

/// <summary>Read-only queries over the catalog. Implemented in the Infrastructure layer.</summary>
public interface ICatalogQueries
{
    Task<IReadOnlyList<ServiceDto>> GetServicesAsync(bool activeOnly, CancellationToken cancellationToken);

    Task<ServiceDto?> GetServiceAsync(Guid id, CancellationToken cancellationToken);

    /// <param name="serviceId">When set, only staff who perform this service are returned.</param>
    Task<IReadOnlyList<StaffDto>> GetStaffAsync(Guid? serviceId, bool activeOnly, CancellationToken cancellationToken);

    Task<StaffDto?> GetStaffMemberAsync(Guid id, CancellationToken cancellationToken);
}
