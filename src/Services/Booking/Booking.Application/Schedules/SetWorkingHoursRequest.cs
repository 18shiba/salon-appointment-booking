using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Booking.Application.Schedules;

/// <summary>Replaces a staff member's whole weekly pattern. Weekdays that are not listed are days off.</summary>
public sealed class SetWorkingHoursRequest
{
    [Required]
    [MaxLength(7)]
    public List<WorkingDayRequest>? Days { get; set; }
}

public sealed class WorkingDayRequest
{
    [Required]
    [JsonConverter(typeof(JsonStringEnumConverter<DayOfWeek>))]
    public DayOfWeek? DayOfWeek { get; set; }

    /// <summary>Local start time, e.g. "10:00".</summary>
    [Required]
    public TimeOnly? Start { get; set; }

    /// <summary>Local end time, e.g. "19:00".</summary>
    [Required]
    public TimeOnly? End { get; set; }
}
