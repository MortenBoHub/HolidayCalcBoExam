namespace BoHolidayCalcService.service.Engine;

public enum HolidayAccount
{
    Weeks1To5,
    Week6
}

public enum CalendarDayType
{
    Working,
    PublicHoliday,
    CompanyDayOff
}

public sealed record CalendarDay(DateOnly Date, CalendarDayType Type);

public sealed record ScheduleDayRule(int Weekday, TimeSpan StartTime, TimeSpan EndTime);

public sealed record WorkScheduleRule(
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    IReadOnlyList<ScheduleDayRule> Days);

public sealed record AccrualEntry(DateOnly EarnedMonth, decimal Hours, HolidayAccount Account);

public sealed record HolidayLot(
    Guid Id,
    HolidayAccount Account,
    decimal InitialHours,
    decimal RemainingHours,
    DateOnly EarnedMonth,
    DateOnly UsageStart,
    DateOnly ExpiryDate,
    int Version);

public sealed record LotAllocation(Guid LotId, decimal Hours);

public sealed record ConsumptionResult(
    IReadOnlyList<LotAllocation> Allocations,
    decimal UnallocatedHours,
    IReadOnlyList<HolidayLot> UpdatedLots);

public sealed record RangeCostResult(decimal TotalHours, int WorkingDayCount);

public sealed record ProjectionResult(
    decimal CurrentHours,
    decimal AccruedHours,
    decimal UsedHours,
    decimal ExpiredHours,
    decimal ProjectedHours,
    decimal DayEquivalent);

public sealed record ValidationResult(bool IsValid, IReadOnlyList<string> Errors);
