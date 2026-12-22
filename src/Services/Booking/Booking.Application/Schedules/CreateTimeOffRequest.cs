using System.ComponentModel.DataAnnotations;

namespace Booking.Application.Schedules;

public sealed class CreateTimeOffRequest
{
    /// <summary>Start instant with an offset, e.g. "2027-01-05T04:30:00Z". Stored as UTC.</summary>
    [Required]
    public DateTimeOffset? StartUtc { get; set; }

    /// <summary>End instant with an offset. Stored as UTC.</summary>
    [Required]
    public DateTimeOffset? EndUtc { get; set; }

    [MaxLength(200)]
    public string? Reason { get; set; }
}
