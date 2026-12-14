namespace BoHolidayCalcService.service.Engine;

public sealed class HolidayEngine
{
    private readonly IClock _clock;

    public HolidayEngine(IClock clock)
    {
        _clock = clock;
    }

    public DateOnly Today => _clock.Today;

    public IReadOnlyList<AccrualEntry> AccrueThrough(
        HolidayAccount account,
        decimal annualHours,
        DateOnly? through = null)
    {
        var date = through ?? _clock.Today;
        var entries = AccrualEngine.ForYear(date.Year, account, annualHours);
        return AccrualEngine.Through(entries, date);
    }

    public IReadOnlyList<AccrualEntry> AccrueCurrentYearThrough(
        HolidayAccount account,
        decimal annualHours) =>
        AccrueThrough(account, annualHours, _clock.Today);

    public RangeCostResult CostRange(
        DateOnly from,
        DateOnly to,
        IReadOnlyList<WorkScheduleRule> schedules,
        IReadOnlyList<CalendarDay>? calendarDays = null) =>
        DayCostEngine.CostForRange(from, to, schedules, calendarDays);

    public ConsumptionResult Consume(
        IReadOnlyList<HolidayLot> lots,
        HolidayAccount account,
        DateOnly date,
        decimal hours) =>
        ConsumptionEngine.Consume(lots, account, date, hours);

    public ProjectionResult Project(
        decimal currentHours,
        IEnumerable<AccrualEntry> accruals,
        IEnumerable<decimal> usage,
        IEnumerable<decimal> expiries,
        decimal hoursPerWorkingDay = 7.4m) =>
        BalanceEngine.Project(currentHours, accruals, usage, expiries, hoursPerWorkingDay);

    public ValidationResult ValidateDebt(
        HolidayAccount account,
        decimal projectedBalanceAtAug31,
        decimal shortfallHours,
        decimal hoursPerWorkingDay,
        int maxDebtDays = BalanceEngine.DebtRules.MaxDebtDaysWeeks1To5) =>
        BalanceEngine.DebtRules.Validate(
            account,
            projectedBalanceAtAug31,
            shortfallHours,
            hoursPerWorkingDay,
            maxDebtDays);
}
