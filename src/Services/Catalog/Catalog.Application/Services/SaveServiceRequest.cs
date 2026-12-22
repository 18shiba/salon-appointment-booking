using System.ComponentModel.DataAnnotations;
using Catalog.Domain.Services;

namespace Catalog.Application.Services;

/// <summary>
/// Body for creating or updating a service. Shape is validated at the API boundary (400);
/// domain rules such as "duration is a multiple of 30" are enforced by the entity (422).
/// </summary>
public sealed class SaveServiceRequest
{
    [Required]
    [MaxLength(SalonService.NameMaxLength)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(SalonService.DescriptionMaxLength)]
    public string? Description { get; init; }

    [Range(1, 24 * 60)]
    public int DurationMinutes { get; init; }

    [Range(typeof(decimal), "0", "99999999.99")]
    public decimal Price { get; init; }
}
