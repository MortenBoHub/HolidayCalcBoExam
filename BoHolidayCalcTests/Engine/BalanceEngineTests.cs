using BoHolidayCalcService.service.Engine;
using Xunit;

namespace BoHolidayCalcTests.Engine;

public sealed class BalanceEngineTests
{
    [Fact]
    public void Project_CombinesCurrentAccrualUsageAndExpiry()
    {
        var accruals = new[]
        {
            new AccrualEntry(new DateOnly(2026, 1, 1), 15.4167m, HolidayAccount.Weeks1To5),
            new AccrualEntry(new DateOnly(2026, 2, 1), 15.4167m, HolidayAccount.Weeks1To5)
        };

        var result = BalanceEngine.Project(10m, accruals, [12m], [1m]);

        Assert.Equal(30.8334m, result.AccruedHours);
        Assert.Equal(12m, result.UsedHours);
        Assert.Equal(1m, result.ExpiredHours);
        Assert.Equal(27.8334m, result.ProjectedHours);
        Assert.Equal(3.76m, result.DayEquivalent);
    }

    [Fact]
    public void DebtRules_MaxDebtIsFiveWorkingDays()
    {
        var max = BalanceEngine.DebtRules.MaxDebtHours(7.4m);

        Assert.Equal(37m, max);
        Assert.True(BalanceEngine.DebtRules.IsDebtAllowed(HolidayAccount.Weeks1To5));
        Assert.False(BalanceEngine.DebtRules.IsDebtAllowed(HolidayAccount.Week6));
    }

    [Fact]
    public void DebtRules_Weeks1To5_AcceptsCapAndRejectsTooLargeDebt()
    {
        var accepted = BalanceEngine.DebtRules.Validate(
            HolidayAccount.Weeks1To5,
            0m,
            37m,
            7.4m);

        var rejected = BalanceEngine.DebtRules.Validate(
            HolidayAccount.Weeks1To5,
            0m,
            37.0001m,
            7.4m);

        Assert.True(accepted.IsValid);
        Assert.Empty(accepted.Errors);
        Assert.False(rejected.IsValid);
        Assert.Contains(rejected.Errors, e => e.Contains("Debt cannot exceed"));
    }

    [Fact]
    public void DebtRules_RejectsNegativeAug31Projection()
    {
        var result = BalanceEngine.DebtRules.Validate(
            HolidayAccount.Weeks1To5,
            -0.0001m,
            0m,
            7.4m);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("31 August"));
    }

    [Fact]
    public void DebtRules_Week6_RejectsAnyShortfall()
    {
        var result = BalanceEngine.DebtRules.Validate(
            HolidayAccount.Week6,
            0m,
            0.0001m,
            7.4m);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.Contains("before it is earned"));
    }
}
