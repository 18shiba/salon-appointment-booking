using Booking.Domain.Appointments;
using Booking.Domain.Common;

namespace Booking.Tests.Domain;

public sealed class AppointmentTests
{
    private static readonly Guid StaffId = Guid.NewGuid();
    private static readonly Guid ServiceId = Guid.NewGuid();
    private static readonly DateTimeOffset Start = new(2027, 1, 5, 4, 30, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static Appointment Book(
        int durationMinutes = 90,
        decimal price = 1500m,
        string customerName = "  Jordan Example  ",
        string reference = "SAL-7K3Q9P",
        DateTimeOffset? start = null) =>
        Appointment.Book(
            reference, StaffId, "Avery Lane", ServiceId, "Colour", durationMinutes, price,
            customerName, "jordan@example.test", "+91 90000 00000", start ?? Start, Now);

    [Fact]
    public void Book_CreatesOneSlotPer30Minutes()
    {
        var appointment = Book(durationMinutes: 90);

        Assert.Equal(
            [Start, Start.AddMinutes(30), Start.AddMinutes(60)],
            appointment.Slots.Select(s => s.SlotStartUtc).ToList());
        Assert.All(appointment.Slots, s =>
        {
            Assert.Equal(appointment.Id, s.AppointmentId);
            Assert.Equal(StaffId, s.StaffId);
        });
    }

    [Fact]
    public void Book_SetsSnapshotEndAndStatus()
    {
        var appointment = Book();

        Assert.Equal("SAL-7K3Q9P", appointment.Reference);
        Assert.Equal("Avery Lane", appointment.StaffName);
        Assert.Equal("Colour", appointment.ServiceName);
        Assert.Equal(90, appointment.DurationMinutes);
        Assert.Equal(1500m, appointment.Price);
        Assert.Equal("Jordan Example", appointment.CustomerName);
        Assert.Equal(Start.AddMinutes(90), appointment.EndUtc);
        Assert.Equal(AppointmentStatus.Booked, appointment.Status);
        Assert.Equal(Now, appointment.CreatedAtUtc);
        Assert.Null(appointment.CancelledAtUtc);
    }

    [Fact]
    public void Book_StoresUtc()
    {
        var istStart = new DateTimeOffset(2027, 1, 5, 10, 0, 0, TimeSpan.FromHours(5.5));

        var appointment = Book(start: istStart);

        Assert.Equal(TimeSpan.Zero, appointment.StartUtc.Offset);
        Assert.Equal(Start, appointment.StartUtc);
        Assert.Equal(TimeSpan.Zero, appointment.Slots.First().SlotStartUtc.Offset);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(45)]
    public void Book_InvalidDuration_Throws(int duration) =>
        Assert.Throws<DomainException>(() => Book(durationMinutes: duration));

    [Fact]
    public void Book_InvalidReference_Throws() =>
        Assert.Throws<DomainException>(() => Book(reference: "SAL-0000"));

    [Fact]
    public void Book_BlankCustomerName_Throws() =>
        Assert.Throws<DomainException>(() => Book(customerName: "   "));

    [Fact]
    public void Book_NegativePrice_Throws() =>
        Assert.Throws<DomainException>(() => Book(price: -1m));
}
