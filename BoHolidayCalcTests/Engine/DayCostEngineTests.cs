using BoHolidayCalcService.service.Engine;
using Xunit;

namespace BoHolidayCalcTests.Engine;

public sealed class DayCostEngineTests
{
    [Fact]
    public void CostForRange_UsesScheduleHoursNotFlatAverage()
    {
        var result = DayCostEngine.CostForRange(
            new DateOnly(2026, 1, 6),
            new DateOnly(2026, 1, 9),
            StandardSchedule());

        Assert.Equal(29.5m, result.TotalHours);
        Assert.Equal(4, result.WorkingDayCount);
    }

    [Fact]
    public void CostForRange_WeekendsCostZero()
    {
        var result = DayCostEngine.CostForRange(
            new DateOnly(2026, 1, 10),
            new DateOnly(2026, 1, 11),
            StandardSchedule());

        Assert.Equal(0m, result.TotalHours);
        Assert.Equal(0, result.WorkingDayCount);
    }

    [Fact]
    public void CostForDate_PublicHolidayCostsZero()
    {
        var calendar = new[]
        {
            new CalendarDay(new DateOnly(2026, 1, 7), CalendarDayType.PublicHoliday)
        };

        var cost = DayCostEngine.CostForDate(new DateOnly(2026, 1, 7), StandardSchedule(), calendar);

        Assert.Equal(0m, cost);
    }

    [Fact]
    public void CostForDate_UsesMostRecentEffectiveSchedule()
    {
        var schedules = new[]
        {
            StandardSchedule()[0],
            new WorkScheduleRule(
                new DateOnly(2026, 2, 1),
                null,
                Enumerable.Range(1, 5)
                    .Select(d => new ScheduleDayRule(d, TimeSpan.FromHours(9), TimeSpan.FromHours(17)))
                    .ToArray())
        };

        var before = DayCostEngine.CostForDate(new DateOnly(2026, 1, 29), schedules);
        var after = DayCostEngine.CostForDate(new DateOnly(2026, 2, 2), schedules);

        Assert.Equal(7.5m, before);
        Assert.Equal(8m, after);
    }

    private static IReadOnlyList<WorkScheduleRule> StandardSchedule() =>
    [
        new WorkScheduleRule(
            new DateOnly(2026, 1, 1),
            null,
            [
                new ScheduleDayRule(1, TimeSpan.FromHours(8), TimeSpan.FromHours(15.5)),
                new ScheduleDayRule(2, TimeSpan.FromHours(8), TimeSpan.FromHours(15.5)),
                new ScheduleDayRule(3, TimeSpan.FromHours(8), TimeSpan.FromHours(15.5)),
                new ScheduleDayRule(4, TimeSpan.FromHours(8), TimeSpan.FromHours(15.5)),
                new ScheduleDayRule(5, TimeSpan.FromHours(8), TimeSpan.FromHours(15))
            ])
    ];
}
