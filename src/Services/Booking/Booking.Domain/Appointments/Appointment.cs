using Booking.Domain.Common;
using Booking.Domain.Schedules;

namespace Booking.Domain.Appointments;

/// <summary>
/// A booked appointment with a snapshot of the service and staff details at booking time,
/// and one <see cref="AppointmentSlot"/> per 30-minute block it occupies.
/// </summary>
/// <remarks>
/// Scheduling rules (working hours, time off, past, horizon, taken slots) are checked by
/// <c>SlotCalculator.CheckStart</c> before booking; this class guards its own invariants.
/// </remarks>
public sealed class Appointment
{
    public const int StaffNameMaxLength = 200;
    public const int ServiceNameMaxLength = 200;
    public const int CustomerNameMaxLength = 100;
    public const int CustomerEmailMaxLength = 254;
    public const int CustomerPhoneMaxLength = 20;

    private readonly List<AppointmentSlot> _slots = [];

    private Appointment()
    {
    }

    public Guid Id { get; private set; }

    public string Reference { get; private set; } = string.Empty;

    public Guid StaffId { get; private set; }

    public string StaffName { get; private set; } = string.Empty;

    public Guid ServiceId { get; private set; }

    public string ServiceName { get; private set; } = string.Empty;

    public int DurationMinutes { get; private set; }

    public decimal Price { get; private set; }

    public string CustomerName { get; private set; } = string.Empty;

    public string CustomerEmail { get; private set; } = string.Empty;

    public string CustomerPhone { get; private set; } = string.Empty;

    public DateTimeOffset StartUtc { get; private set; }

    public DateTimeOffset EndUtc { get; private set; }

    public AppointmentStatus Status { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public DateTimeOffset? CancelledAtUtc { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public IReadOnlyCollection<AppointmentSlot> Slots => _slots;

    public static Appointment Book(
        string reference,
        Guid staffId,
        string staffName,
        Guid serviceId,
        string serviceName,
        int durationMinutes,
        decimal price,
        string customerName,
        string customerEmail,
        string customerPhone,
        DateTimeOffset startUtc,
        DateTimeOffset createdAtUtc)
    {
        if (!BookingReference.IsValid(reference))
        {
            throw new DomainException($"'{reference}' is not a valid booking reference.");
        }

        if (staffId == Guid.Empty || serviceId == Guid.Empty)
        {
            throw new DomainException("Staff id and service id are required.");
        }

        if (durationMinutes <= 0 || durationMinutes % SlotBoundary.SlotMinutes != 0)
        {
            throw new DomainException($"Duration must be a positive multiple of {SlotBoundary.SlotMinutes} minutes.");
        }

        if (price < 0)
        {
            throw new DomainException("Price can't be negative.");
        }

        var start = startUtc.ToUniversalTime();
        var appointment = new Appointment
        {
            Id = Guid.NewGuid(),
            Reference = reference,
            StaffId = staffId,
            StaffName = Required(staffName, "Staff name", StaffNameMaxLength),
            ServiceId = serviceId,
            ServiceName = Required(serviceName, "Service name", ServiceNameMaxLength),
            DurationMinutes = durationMinutes,
            Price = price,
            CustomerName = Required(customerName, "Customer name", CustomerNameMaxLength),
            CustomerEmail = Required(customerEmail, "Customer email", CustomerEmailMaxLength),
            CustomerPhone = Required(customerPhone, "Customer phone", CustomerPhoneMaxLength),
            StartUtc = start,
            EndUtc = start.AddMinutes(durationMinutes),
            Status = AppointmentStatus.Booked,
            CreatedAtUtc = createdAtUtc.ToUniversalTime(),
        };

        for (var i = 0; i < durationMinutes / SlotBoundary.SlotMinutes; i++)
        {
            appointment._slots.Add(new AppointmentSlot(
                appointment.Id, staffId, start.AddMinutes(i * SlotBoundary.SlotMinutes)));
        }

        return appointment;
    }

    private static string Required(string? value, string name, int maxLength)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new DomainException($"{name} is required.");
        }

        if (trimmed.Length > maxLength)
        {
            throw new DomainException($"{name} must be at most {maxLength} characters.");
        }

        return trimmed;
    }
}
