using BoHolidayCalcService.service.Engine;
using Xunit;

namespace BoHolidayCalcTests.Engine;

public sealed class AccrualEngineTests
{
    [Fact]
    public void ForYear_Weeks1To5_Totals185Hours()
    {
        var entries = AccrualEngine.ForYear(2026, HolidayAccount.Weeks1To5, AccrualEngine.FullTimeAnnualHoursWeeks1To5);

        Assert.Equal(12, entries.Count);
        Assert.Equal(185m, entries.Sum(e => e.Hours));
        Assert.Equal(15.4167m, entries[0].Hours);
        Assert.All(entries, e => Assert.Equal(HolidayAccount.Weeks1To5, e.Account));
    }

    [Fact]
    public void ForYear_Week6_Totals37Hours()
    {
        var entries = AccrualEngine.ForYear(2026, HolidayAccount.Week6, AccrualEngine.FullTimeAnnualHoursWeek6);

        Assert.Equal(12, entries.Count);
        Assert.Equal(37m, entries.Sum(e => e.Hours));
        Assert.Equal(3.0833m, entries[0].Hours);
        Assert.All(entries, e => Assert.Equal(HolidayAccount.Week6, e.Account));
    }

    [Fact]
    public void Through_OnlyReturnsEntriesUpToGivenMonth()
    {
        var entries = AccrualEngine.ForYear(2026, HolidayAccount.Weeks1To5, 185m);

        var throughMay = AccrualEngine.Through(entries, new DateOnly(2026, 5, 31));

        Assert.Equal(5, throughMay.Count);
        Assert.Equal(new DateOnly(2026, 5, 1), throughMay[^1].EarnedMonth);
    }

    [Fact]
    public void ForHolidayYear_RunsSeptemberToAugustAndTotals185Hours()
    {
        var entries = AccrualEngine.ForHolidayYear(
            2026,
            HolidayAccount.Weeks1To5,
            AccrualEngine.FullTimeAnnualHoursWeeks1To5);

        Assert.Equal(12, entries.Count);
        Assert.Equal(new DateOnly(2026, 9, 1), entries[0].EarnedMonth);
        Assert.Equal(new DateOnly(2027, 8, 1), entries[^1].EarnedMonth);
        Assert.Equal(185m, entries.Sum(e => e.Hours));
    }

    [Fact]
    public void ForEmploymentYear_ProratesByEmployedDays()
    {
        var entries = AccrualEngine.ForEmploymentYear(
            2026,
            new DateOnly(2026, 4, 15),
            new DateOnly(2026, 8, 31),
            HolidayAccount.Weeks1To5,
            185m);

        Assert.Equal(5, entries.Count);
        Assert.Equal(new DateOnly(2026, 4, 1), entries[0].EarnedMonth);
        Assert.Equal(new DateOnly(2026, 8, 1), entries[^1].EarnedMonth);
        Assert.True(entries.Sum(e => e.Hours) > 0);
        Assert.True(entries.Sum(e => e.Hours) < 185m);
    }
}
