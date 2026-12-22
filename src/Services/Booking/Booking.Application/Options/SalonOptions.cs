using System.ComponentModel.DataAnnotations;

namespace Booking.Application.Options;

/// <summary>
/// Salon-wide settings, bound from the "Salon" configuration section.
/// </summary>
public sealed class SalonOptions
{
    public const string SectionName = "Salon";

    /// <summary>
    /// The salon's single time zone as an IANA id (e.g. "Asia/Kolkata").
    /// Slots start at :00 and :30 in this zone. Checked by <see cref="SalonOptionsValidator"/>.
    /// </summary>
    [Required]
    public string TimeZone { get; set; } = string.Empty;
}
