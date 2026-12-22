using System.ComponentModel.DataAnnotations;

namespace Booking.Application.Appointments;

public sealed class CreateAppointmentRequest
{
    [Required]
    public Guid? ServiceId { get; set; }

    /// <summary>Required. For "any staff", send the staff id from the chosen availability slot.</summary>
    [Required]
    public Guid? StaffId { get; set; }

    /// <summary>Start instant with an offset, e.g. "2027-01-05T04:30:00Z" (10:00 IST).</summary>
    [Required]
    public DateTimeOffset? StartUtc { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string? CustomerName { get; set; }

    [Required]
    [EmailAddress]
    [MaxLength(254)]
    public string? CustomerEmail { get; set; }

    /// <summary>7–20 characters: digits, spaces, and + - ( ).</summary>
    [Required]
    [RegularExpression(@"^[0-9 +()\-]{7,20}$", ErrorMessage = "Phone must be 7-20 characters: digits, spaces, and + - ( ).")]
    public string? CustomerPhone { get; set; }
}
