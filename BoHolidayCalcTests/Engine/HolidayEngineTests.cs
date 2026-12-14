using BoHolidayCalcService.service.Engine;
using Xunit;

namespace BoHolidayCalcTests.Engine;

public sealed class HolidayEngineTests
{
    [Fact]
    public void AccrueCurrentYearThrough_UsesInjectedClock()
    {
        var engine = new HolidayEngine(new FakeClock(new DateOnly(2026, 5, 15)));

        var entries = engine.AccrueCurrentYearThrough(
            HolidayAccount.Weeks1To5,
            AccrualEngine.FullTimeAnnualHoursWeeks1To5);

        Assert.Equal(new DateOnly(2026, 5, 15), engine.Today);
        Assert.Equal(5, entries.Count);
        Assert.Equal(new DateOnly(2026, 5, 1), entries[^1].EarnedMonth);
    }

    private sealed class FakeClock : IClock
    {
        public FakeClock(DateOnly today)
        {
            Today = today;
        }

        public DateOnly Today { get; }
    }
}
