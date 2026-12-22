using System.ComponentModel.DataAnnotations;

namespace Booking.Application.Options;

/// <summary>
/// Booking rules, bound from the "Booking" configuration section.
/// </summary>
public sealed class BookingOptions
{
    public const string SectionName = "Booking";

    /// <summary>How many days ahead an appointment may start (rule R5).</summary>
    [Range(1, 365)]
    public int HorizonDays { get; set; }

    /// <summary>Cancellation is allowed until this many minutes before the start (rule R8).</summary>
    [Range(0, 1440)]
    public int CancellationCutoffMinutes { get; set; }
}
