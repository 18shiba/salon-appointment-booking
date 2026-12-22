using System.Text.Json.Serialization;
using Booking.Domain.Appointments;

namespace Booking.Application.Appointments;

public sealed record AppointmentDto(
    string Reference,
    [property: JsonConverter(typeof(JsonStringEnumConverter<AppointmentStatus>))] AppointmentStatus Status,
    Guid StaffId,
    string StaffName,
    Guid ServiceId,
    string ServiceName,
    int DurationMinutes,
    decimal Price,
    DateTimeOffset StartUtc,
    DateTimeOffset EndUtc,
    string CustomerName,
    string CustomerEmail,
    string CustomerPhone,
    DateTimeOffset CreatedAtUtc)
{
    public static AppointmentDto From(Appointment a) => new(
        a.Reference,
        a.Status,
        a.StaffId,
        a.StaffName,
        a.ServiceId,
        a.ServiceName,
        a.DurationMinutes,
        a.Price,
        a.StartUtc,
        a.EndUtc,
        a.CustomerName,
        a.CustomerEmail,
        a.CustomerPhone,
        a.CreatedAtUtc);
}
