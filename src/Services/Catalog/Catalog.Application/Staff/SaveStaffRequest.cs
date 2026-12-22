using System.ComponentModel.DataAnnotations;
using Catalog.Domain.Staff;

namespace Catalog.Application.Staff;

/// <summary>Body for creating or updating a staff member.</summary>
public sealed class SaveStaffRequest
{
    [Required]
    [MaxLength(StaffMember.DisplayNameMaxLength)]
    public string DisplayName { get; init; } = string.Empty;

    [MaxLength(StaffMember.BioMaxLength)]
    public string? Bio { get; init; }
}
