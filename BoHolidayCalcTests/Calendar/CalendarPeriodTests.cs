using BoHolidayCalcService.service.Calendar;
using Xunit;

namespace BoHolidayCalcTests.Calendar;

public sealed class CalendarPeriodTests
{
    [Fact]
    public void ForYear_HolidayYear_RunsFromSeptemberToFollowingAugust()
    {
        var period = CalendarPeriod.For(2026, CalendarYearMode.HolidayYear);

        Assert.Equal(new DateOnly(2026, 9, 1), period.From);
        Assert.Equal(new DateOnly(2027, 8, 31), period.To);
        Assert.Equal("2026/27", period.Label);
    }

    [Fact]
    public void ForYear_CalendarYear_RunsFromJanuaryToDecember()
    {
        var period = CalendarPeriod.For(2026, CalendarYearMode.CalendarYear);

        Assert.Equal(new DateOnly(2026, 1, 1), period.From);
        Assert.Equal(new DateOnly(2026, 12, 31), period.To);
        Assert.Equal("2026", period.Label);
    }
}
