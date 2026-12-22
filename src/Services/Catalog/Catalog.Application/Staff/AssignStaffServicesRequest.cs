using System.ComponentModel.DataAnnotations;

namespace Catalog.Application.Staff;

/// <summary>Replaces the full set of services a staff member performs. An empty list removes them all.</summary>
public sealed class AssignStaffServicesRequest
{
    [Required]
    [MaxLength(100)]
    public IReadOnlyList<Guid> ServiceIds { get; init; } = [];
}
