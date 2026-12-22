using System.Text.Json.Serialization;

namespace Booking.Application.Schedules;

/// <summary>Working hours for one weekday, in the salon's local time.</summary>
public sealed record WorkingHoursDto(
    [property: JsonConverter(typeof(JsonStringEnumConverter<DayOfWeek>))] DayOfWeek DayOfWeek,
    TimeOnly Start,
    TimeOnly End);
