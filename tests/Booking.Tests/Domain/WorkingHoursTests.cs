using Booking.Domain.Common;
using Booking.Domain.Schedules;

namespace Booking.Tests.Domain;

public sealed class WorkingHoursTests
{
    private static readonly Guid StaffId = Guid.NewGuid();

    [Fact]
    public void Create_ValidRange_Succeeds()
    {
        var hours = WorkingHours.Create(StaffId, DayOfWeek.Monday, new TimeOnly(10, 0), new TimeOnly(19, 30));

        Assert.Equal(DayOfWeek.Monday, hours.DayOfWeek);
        Assert.Equal(new TimeOnly(10, 0), hours.StartLocal);
        Assert.Equal(new TimeOnly(19, 30), hours.EndLocal);
    }

    [Theory]
    [InlineData(10, 0, 10, 0)]
    [InlineData(19, 0, 10, 0)]
    public void Create_StartNotBeforeEnd_Throws(int startHour, int startMinute, int endHour, int endMinute)
    {
        Assert.Throws<DomainException>(() => WorkingHours.Create(
            StaffId, DayOfWeek.Monday, new TimeOnly(startHour, startMinute), new TimeOnly(endHour, endMinute)));
    }

    [Theory]
    [InlineData(10, 15, 19, 0)]
    [InlineData(10, 0, 18, 45)]
    public void Create_OffSlotBoundary_Throws(int startHour, int startMinute, int endHour, int endMinute)
    {
        Assert.Throws<DomainException>(() => WorkingHours.Create(
            StaffId, DayOfWeek.Monday, new TimeOnly(startHour, startMinute), new TimeOnly(endHour, endMinute)));
    }

    [Fact]
    public void Create_InvalidDayOfWeek_Throws()
    {
        Assert.Throws<DomainException>(() => WorkingHours.Create(
            StaffId, (DayOfWeek)9, new TimeOnly(10, 0), new TimeOnly(19, 0)));
    }

    [Fact]
    public void CreateWeeklyPattern_SameDayTwice_Throws()
    {
        var days = new[]
        {
            (DayOfWeek.Friday, new TimeOnly(10, 0), new TimeOnly(14, 0)),
            (DayOfWeek.Friday, new TimeOnly(15, 0), new TimeOnly(19, 0)),
        };

        Assert.Throws<DomainException>(() => WorkingHours.CreateWeeklyPattern(StaffId, days));
    }

    [Fact]
    public void CreateWeeklyPattern_EmptyList_MeansAllDaysOff()
    {
        Assert.Empty(WorkingHours.CreateWeeklyPattern(StaffId, []));
    }
}
