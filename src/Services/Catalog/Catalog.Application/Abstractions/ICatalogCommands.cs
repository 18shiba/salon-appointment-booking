using Catalog.Application.Services;
using Catalog.Application.Staff;

namespace Catalog.Application.Abstractions;

/// <summary>
/// Admin write operations over the catalog. Implemented in the Infrastructure layer.
/// Methods return null (or false) when the target doesn't exist; they throw
/// <c>DomainException</c> for broken business rules and <c>ConflictException</c> for duplicates.
/// </summary>
public interface ICatalogCommands
{
    Task<ServiceDto> CreateServiceAsync(SaveServiceRequest request, CancellationToken cancellationToken);

    Task<ServiceDto?> UpdateServiceAsync(Guid id, SaveServiceRequest request, CancellationToken cancellationToken);

    Task<bool> DeactivateServiceAsync(Guid id, CancellationToken cancellationToken);

    Task<StaffDto> CreateStaffAsync(SaveStaffRequest request, CancellationToken cancellationToken);

    Task<StaffDto?> UpdateStaffAsync(Guid id, SaveStaffRequest request, CancellationToken cancellationToken);

    Task<StaffDto?> AssignStaffServicesAsync(Guid id, AssignStaffServicesRequest request, CancellationToken cancellationToken);

    Task<bool> DeactivateStaffAsync(Guid id, CancellationToken cancellationToken);
}
