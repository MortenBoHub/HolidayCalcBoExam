using BoHolidayCalcService.service.Engine;
using Xunit;

namespace BoHolidayCalcTests.Engine;

public sealed class ConsumptionEngineTests
{
    [Fact]
    public void Consume_UsesEarliestExpiringLotFirst()
    {
        var early = Lot("early", 10m, new DateOnly(2026, 9, 30), new DateOnly(2026, 1, 1));
        var late = Lot("late", 20m, new DateOnly(2026, 12, 31), new DateOnly(2026, 3, 1));

        var result = ConsumptionEngine.Consume(
            [early, late],
            HolidayAccount.Weeks1To5,
            new DateOnly(2026, 8, 15),
            15m);

        Assert.Equal(2, result.Allocations.Count);
        Assert.Equal(early.Id, result.Allocations[0].LotId);
        Assert.Equal(10m, result.Allocations[0].Hours);
        Assert.Equal(late.Id, result.Allocations[1].LotId);
        Assert.Equal(5m, result.Allocations[1].Hours);
        Assert.Equal(0m, result.UnallocatedHours);
        Assert.Equal(0m, result.UpdatedLots.Single(l => l.Id == early.Id).RemainingHours);
        Assert.Equal(15m, result.UpdatedLots.Single(l => l.Id == late.Id).RemainingHours);
    }

    [Fact]
    public void Consume_Week6BeforeUsageStart_LeavesShortfall()
    {
        var lot = Lot("week6", 20m, new DateOnly(2026, 12, 31), new DateOnly(2026, 6, 1)) with
        {
            Account = HolidayAccount.Week6,
            UsageStart = new DateOnly(2026, 6, 1)
        };

        var result = ConsumptionEngine.Consume(
            [lot],
            HolidayAccount.Week6,
            new DateOnly(2026, 5, 15),
            5m);

        Assert.Empty(result.Allocations);
        Assert.Equal(5m, result.UnallocatedHours);
    }

    [Fact]
    public void Consume_Weeks1To5_OnlyUsesLotsEarnedByRequestMonth()
    {
        var lot = Lot("august", 20m, new DateOnly(2026, 12, 31), new DateOnly(2026, 8, 1));

        var before = ConsumptionEngine.Consume(
            [lot],
            HolidayAccount.Weeks1To5,
            new DateOnly(2026, 7, 15),
            5m);

        var after = ConsumptionEngine.Consume(
            [lot],
            HolidayAccount.Weeks1To5,
            new DateOnly(2026, 8, 15),
            5m);

        Assert.Equal(5m, before.UnallocatedHours);
        Assert.Empty(before.Allocations);
        Assert.Equal(0m, after.UnallocatedHours);
        Assert.Equal(5m, after.Allocations.Sum(a => a.Hours));
    }

    private static HolidayLot Lot(string name, decimal hours, DateOnly expiry, DateOnly earnedMonth) =>
        new(
            Id(name),
            HolidayAccount.Weeks1To5,
            hours,
            hours,
            earnedMonth,
            new DateOnly(2026, 1, 1),
            expiry,
            1);

    private static Guid Id(string name) => name switch
    {
        "early" => Guid.Parse("11111111-1111-1111-1111-111111111111"),
        "late" => Guid.Parse("22222222-2222-2222-2222-222222222222"),
        "week6" => Guid.Parse("33333333-3333-3333-3333-333333333333"),
        "august" => Guid.Parse("44444444-4444-4444-4444-444444444444"),
        _ => throw new ArgumentOutOfRangeException(nameof(name), name, "Unknown test lot.")
    };
}
