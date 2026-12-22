using Booking.Domain.Availability;
using Booking.Domain.Common;
using Booking.Domain.Schedules;

namespace Booking.Tests.Domain;

public sealed class SlotCalculatorTests
{
    private static readonly Guid StaffId = Guid.NewGuid();
    private static readonly TimeZoneInfo India = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
    private static readonly TimeZoneInfo London = TimeZoneInfo.FindSystemTimeZoneById("Europe/London");
    private static readonly TimeSpan Ist = TimeSpan.FromHours(5.5);

    // 2027-01-05 is a Tuesday.
    private static readonly DateOnly Tuesday = new(2027, 1, 5);
    private static readonly DateTimeOffset LongBefore = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset MarchFirst = new(2027, 3, 1, 0, 0, 0, TimeSpan.Zero);

    private static DateTimeOffset IstOn(DateOnly date, int hour, int minute) =>
        new(date.Year, date.Month, date.Day, hour, minute, 0, Ist);

    private static DateTimeOffset IstTuesday(int hour, int minute) => IstOn(Tuesday, hour, minute);

    private static DateTimeOffset Utc(int year, int month, int day, int hour, int minute) =>
        new(year, month, day, hour, minute, 0, TimeSpan.Zero);

    private static List<WorkingHours> EveryDay(int startHour, int endHour, params DayOfWeek[] daysOff) =>
        Enum.GetValues<DayOfWeek>()
            .Where(day => !daysOff.Contains(day))
            .Select(day => WorkingHours.Create(StaffId, day, new TimeOnly(startHour, 0), new TimeOnly(endHour, 0)))
            .ToList();

    private static SlotRequest Request(
        DateOnly? date = null,
        int duration = 30,
        IReadOnlyCollection<WorkingHours>? workingHours = null,
        IReadOnlyCollection<TimeOff>? timeOff = null,
        IReadOnlyCollection<DateTimeOffset>? busy = null,
        DateTimeOffset? now = null,
        int horizonDays = 60,
        TimeZoneInfo? zone = null) =>
        new(
            date ?? Tuesday,
            duration,
            workingHours ?? EveryDay(10, 19),
            timeOff ?? [],
            busy ?? [],
            now ?? LongBefore,
            horizonDays,
            zone ?? India);

    [Fact]
    public void FullDay_Ist_Returns18SlotsFrom0430Z()
    {
        var starts = SlotCalculator.GetAvailableStarts(Request());

        Assert.Equal(18, starts.Count);
        Assert.Equal(Utc(2027, 1, 5, 4, 30), starts[0]);  // 10:00 IST
        Assert.Equal(Utc(2027, 1, 5, 13, 0), starts[^1]); // 18:30 IST
    }

    [Fact]
    public void LongService_LastStartStillFitsBeforeEndOfDay()
    {
        var starts = SlotCalculator.GetAvailableStarts(Request(duration: 120));

        Assert.Equal(15, starts.Count); // 10:00 .. 17:00
        Assert.Equal(IstTuesday(17, 0), starts[^1]);
    }

    [Fact]
    public void DayOff_ReturnsEmpty()
    {
        var starts = SlotCalculator.GetAvailableStarts(Request(workingHours: EveryDay(10, 19, DayOfWeek.Tuesday)));

        Assert.Empty(starts);
    }

    [Fact]
    public void DurationLongerThanWorkingDay_ReturnsEmpty()
    {
        var starts = SlotCalculator.GetAvailableStarts(Request(duration: 90, workingHours: EveryDay(10, 11)));

        Assert.Empty(starts);
    }

    [Fact]
    public void TimeOff_RemovesEveryStartWhoseAppointmentWouldOverlapIt()
    {
        var lunch = TimeOff.Create(StaffId, IstTuesday(12, 0), IstTuesday(13, 0), "Lunch", India);

        var starts = SlotCalculator.GetAvailableStarts(Request(duration: 60, timeOff: [lunch]));

        Assert.DoesNotContain(IstTuesday(11, 30), starts);
        Assert.DoesNotContain(IstTuesday(12, 0), starts);
        Assert.DoesNotContain(IstTuesday(12, 30), starts);
        Assert.Contains(IstTuesday(11, 0), starts); // ends exactly when the time off starts
        Assert.Contains(IstTuesday(13, 0), starts); // starts exactly when it ends
    }

    [Fact]
    public void MultiDayTimeOff_EmptiesTheWholeDay()
    {
        var leave = TimeOff.Create(StaffId, IstOn(new DateOnly(2027, 1, 4), 0, 0), IstOn(new DateOnly(2027, 1, 7), 0, 0), "Leave", India);

        var starts = SlotCalculator.GetAvailableStarts(Request(timeOff: [leave]));

        Assert.Empty(starts);
    }

    [Fact]
    public void BusySlot_RemovesStartsThatWouldUseIt()
    {
        var starts = SlotCalculator.GetAvailableStarts(Request(duration: 60, busy: [IstTuesday(14, 0)]));

        Assert.DoesNotContain(IstTuesday(13, 30), starts);
        Assert.DoesNotContain(IstTuesday(14, 0), starts);
        Assert.Contains(IstTuesday(13, 0), starts);
        Assert.Contains(IstTuesday(14, 30), starts);
    }

    [Fact]
    public void Now_MidSlot_FirstStartIsTheNextBoundary()
    {
        var starts = SlotCalculator.GetAvailableStarts(Request(now: IstTuesday(12, 10)));

        Assert.Equal(IstTuesday(12, 30), starts[0]);
    }

    [Fact]
    public void Now_ExactlyOnBoundary_ThatStartIsExcluded()
    {
        var starts = SlotCalculator.GetAvailableStarts(Request(now: IstTuesday(12, 0)));

        Assert.Equal(IstTuesday(12, 30), starts[0]);
    }

    [Fact]
    public void PastDate_ReturnsEmpty()
    {
        var starts = SlotCalculator.GetAvailableStarts(Request(now: IstOn(new DateOnly(2027, 1, 6), 9, 0)));

        Assert.Empty(starts);
    }

    [Fact]
    public void DateBeyondHorizon_ReturnsEmpty()
    {
        // now + 60 days = 2027-03-06 12:00 IST; the next day is beyond it.
        var starts = SlotCalculator.GetAvailableStarts(Request(date: new DateOnly(2027, 3, 7), now: IstTuesday(12, 0)));

        Assert.Empty(starts);
    }

    [Fact]
    public void HorizonBoundaryDay_KeepsStartsUpToAndIncludingTheLimit()
    {
        var lastDay = new DateOnly(2027, 3, 6);

        var starts = SlotCalculator.GetAvailableStarts(Request(date: lastDay, now: IstTuesday(12, 0)));

        Assert.Equal(5, starts.Count); // 10:00 .. 12:00
        Assert.Equal(IstOn(lastDay, 12, 0), starts[^1]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    [InlineData(45)]
    public void InvalidDuration_Throws(int duration)
    {
        Assert.Throws<DomainException>(() => SlotCalculator.GetAvailableStarts(Request(duration: duration)));
    }

    [Fact]
    public void Output_IsUtcSorted_AndDoesNotDependOnInputOrder()
    {
        var hours = EveryDay(10, 19);
        hours.Reverse();
        // Busy starts given in IST offset and out of order still match by instant.
        var busy = new[] { IstTuesday(16, 0), IstTuesday(11, 0) };

        var starts = SlotCalculator.GetAvailableStarts(Request(workingHours: hours, busy: busy));

        Assert.All(starts, start => Assert.Equal(TimeSpan.Zero, start.Offset));
        Assert.Equal(starts.Order().ToList(), starts);
        Assert.Equal(16, starts.Count);
        Assert.DoesNotContain(IstTuesday(11, 0), starts);
        Assert.DoesNotContain(IstTuesday(16, 0), starts);
    }

    [Fact]
    public void Dst_SpringForwardDay_LocalTenIsNineUtc()
    {
        var before = SlotCalculator.GetAvailableStarts(Request(date: new DateOnly(2027, 3, 27), now: MarchFirst, zone: London));
        var after = SlotCalculator.GetAvailableStarts(Request(date: new DateOnly(2027, 3, 28), now: MarchFirst, zone: London));

        Assert.Equal(Utc(2027, 3, 27, 10, 0), before[0]); // GMT
        Assert.Equal(Utc(2027, 3, 28, 9, 0), after[0]);   // BST
        Assert.Equal(18, after.Count);
    }

    [Fact]
    public void Dst_FallBackDay_LocalTenIsTenUtc()
    {
        var starts = SlotCalculator.GetAvailableStarts(Request(date: new DateOnly(2027, 10, 31), now: Utc(2027, 10, 1, 0, 0), zone: London));

        Assert.Equal(Utc(2027, 10, 31, 10, 0), starts[0]);
        Assert.Equal(18, starts.Count);
    }

    [Fact]
    public void Dst_SpringForwardNight_UsesRealElapsedHours()
    {
        // 00:00 GMT to 04:00 BST is 3 real hours.
        var starts = SlotCalculator.GetAvailableStarts(Request(date: new DateOnly(2027, 3, 28), workingHours: EveryDay(0, 4), now: MarchFirst, zone: London));

        Assert.Equal(6, starts.Count);
        Assert.Equal(Utc(2027, 3, 28, 0, 0), starts[0]);
        Assert.Equal(Utc(2027, 3, 28, 2, 30), starts[^1]);
        Assert.Equal(starts.Distinct().Count(), starts.Count);
    }

    [Fact]
    public void Dst_SpringForward_StartInsideTheGap_MovesToTheEndOfTheGap()
    {
        // 01:00 local does not exist on 2027-03-28; work starts at 02:00 BST = 01:00Z.
        var hours = new[] { WorkingHours.Create(StaffId, DayOfWeek.Sunday, new TimeOnly(1, 0), new TimeOnly(4, 0)) };

        var starts = SlotCalculator.GetAvailableStarts(Request(date: new DateOnly(2027, 3, 28), workingHours: hours, now: MarchFirst, zone: London));

        Assert.Equal(4, starts.Count);
        Assert.Equal(Utc(2027, 3, 28, 1, 0), starts[0]);
    }

    [Fact]
    public void Dst_FallBackNight_UsesRealElapsedHours()
    {
        // 00:00 BST (23:00Z the day before) to 04:00 GMT is 5 real hours.
        var starts = SlotCalculator.GetAvailableStarts(Request(
            date: new DateOnly(2027, 10, 31),
            workingHours: EveryDay(0, 4),
            now: Utc(2027, 10, 1, 0, 0),
            zone: London));

        Assert.Equal(10, starts.Count);
        Assert.Equal(Utc(2027, 10, 30, 23, 0), starts[0]);
        Assert.Equal(Utc(2027, 10, 31, 3, 30), starts[^1]);
        Assert.Equal(starts.Distinct().Count(), starts.Count);
    }

    // CheckStart (T13): the booking-side view of the same rules.

    [Fact]
    public void CheckStart_FreeSlot_IsAvailable() =>
        Assert.Equal(SlotCheck.Available, SlotCalculator.CheckStart(Request(), IstTuesday(10, 0)));

    [Fact]
    public void CheckStart_OffGrid_IsNotOnSlotBoundary() =>
        Assert.Equal(SlotCheck.NotOnSlotBoundary, SlotCalculator.CheckStart(Request(), IstTuesday(10, 15)));

    [Fact]
    public void CheckStart_NowOrEarlier_IsInPast() =>
        Assert.Equal(SlotCheck.InPast, SlotCalculator.CheckStart(Request(now: IstTuesday(12, 0)), IstTuesday(12, 0)));

    [Fact]
    public void CheckStart_AfterTheHorizon_IsBeyondHorizon()
    {
        var date = new DateOnly(2027, 3, 15);

        Assert.Equal(SlotCheck.BeyondHorizon, SlotCalculator.CheckStart(Request(date: date), IstOn(date, 10, 0)));
    }

    [Fact]
    public void CheckStart_BeforeOpeningOrRunningPastClosing_IsOutsideWorkingHours()
    {
        Assert.Equal(SlotCheck.OutsideWorkingHours, SlotCalculator.CheckStart(Request(), IstTuesday(9, 30)));
        Assert.Equal(SlotCheck.OutsideWorkingHours, SlotCalculator.CheckStart(Request(duration: 120), IstTuesday(17, 30)));
        Assert.Equal(SlotCheck.OutsideWorkingHours,
            SlotCalculator.CheckStart(Request(workingHours: EveryDay(10, 19, DayOfWeek.Tuesday)), IstTuesday(10, 0)));
    }

    [Fact]
    public void CheckStart_DuringTimeOff_OverlapsTimeOff()
    {
        var lunch = TimeOff.Create(StaffId, IstTuesday(12, 0), IstTuesday(13, 0), "Lunch", India);

        Assert.Equal(SlotCheck.OverlapsTimeOff, SlotCalculator.CheckStart(Request(duration: 60, timeOff: [lunch]), IstTuesday(11, 30)));
    }

    [Fact]
    public void CheckStart_UsesABusySlot_IsSlotTaken() =>
        Assert.Equal(SlotCheck.SlotTaken, SlotCalculator.CheckStart(Request(duration: 60, busy: [IstTuesday(14, 0)]), IstTuesday(13, 30)));

    [Fact]
    public void CheckStart_AgreesWithGetAvailableStarts()
    {
        var lunch = TimeOff.Create(StaffId, IstTuesday(12, 0), IstTuesday(13, 0), "Lunch", India);
        var request = Request(duration: 60, timeOff: [lunch], busy: [IstTuesday(15, 0)], now: IstTuesday(10, 10));
        var available = SlotCalculator.GetAvailableStarts(request).ToHashSet();

        for (var start = IstTuesday(8, 0); start <= IstTuesday(20, 0); start = start.AddMinutes(15))
        {
            Assert.Equal(available.Contains(start), SlotCalculator.CheckStart(request, start) == SlotCheck.Available);
        }
    }
}
