using Booking.Domain.Common;
using Booking.Domain.Schedules;

namespace Booking.Tests.Domain;

public sealed class TimeOffTests
{
    private static readonly Guid StaffId = Guid.NewGuid();
    private static readonly TimeZoneInfo India = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");

    private static DateTimeOffset Utc(int hour, int minute) => new(2027, 1, 5, hour, minute, 0, TimeSpan.Zero);

    [Fact]
    public void Create_OnIstBoundary_StoresUtc()
    {
        // 04:30Z = 10:00 IST, 08:30Z = 14:00 IST.
        var start = new DateTimeOffset(2027, 1, 5, 10, 0, 0, TimeSpan.FromHours(5.5));
        var timeOff = TimeOff.Create(StaffId, start, Utc(8, 30), "  Training  ", India);

        Assert.Equal(Utc(4, 30), timeOff.StartUtc);
        Assert.Equal(TimeSpan.Zero, timeOff.StartUtc.Offset);
        Assert.Equal("Training", timeOff.Reason);
    }

    [Fact]
    public void Create_OnUtcHourButOffIstGrid_IsStillValid()
    {
        // 04:00Z = 09:30 IST, which is on the grid.
        var timeOff = TimeOff.Create(StaffId, Utc(4, 0), Utc(5, 0), null, India);

        Assert.Null(timeOff.Reason);
    }

    [Fact]
    public void Create_OffIstGrid_Throws()
    {
        // 04:15Z = 09:45 IST.
        Assert.Throws<DomainException>(() => TimeOff.Create(StaffId, Utc(4, 15), Utc(5, 30), null, India));
    }

    [Fact]
    public void Create_BoundaryIsCheckedInTheSalonZone_NotUtc()
    {
        // Nepal is UTC+5:45, so 04:15Z = 10:00 local: valid there, invalid in IST.
        var nepal = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kathmandu");

        var timeOff = TimeOff.Create(StaffId, Utc(4, 15), Utc(5, 15), null, nepal);

        Assert.Equal(Utc(4, 15), timeOff.StartUtc);
    }

    [Fact]
    public void Create_StartNotBeforeEnd_Throws()
    {
        Assert.Throws<DomainException>(() => TimeOff.Create(StaffId, Utc(5, 0), Utc(5, 0), null, India));
        Assert.Throws<DomainException>(() => TimeOff.Create(StaffId, Utc(6, 0), Utc(5, 0), null, India));
    }

    [Fact]
    public void Create_ReasonTooLong_Throws()
    {
        Assert.Throws<DomainException>(() => TimeOff.Create(StaffId, Utc(4, 30), Utc(5, 30), new string('x', 201), India));
    }

    [Theory]
    [InlineData(6, 30, 8, 30, true)]   // overlaps the start
    [InlineData(4, 30, 5, 0, true)]    // inside
    [InlineData(3, 30, 9, 30, true)]   // covers it
    [InlineData(2, 30, 4, 30, false)]  // ends exactly when it starts
    [InlineData(8, 30, 9, 30, false)]  // starts exactly when it ends
    public void Overlaps_UsesHalfOpenRanges(int startHour, int startMinute, int endHour, int endMinute, bool expected)
    {
        var timeOff = TimeOff.Create(StaffId, Utc(4, 30), Utc(8, 30), null, India);

        Assert.Equal(expected, timeOff.Overlaps(Utc(startHour, startMinute), Utc(endHour, endMinute)));
    }
}
