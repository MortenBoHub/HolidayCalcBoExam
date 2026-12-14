namespace BoHolidayCalcService.service.Engine;

public static class DayCostEngine
{
    public static decimal CostForDate(
        DateOnly date,
        IReadOnlyList<WorkScheduleRule> schedules,
        IReadOnlyList<CalendarDay>? calendarDays = null)
    {
        var calendar = calendarDays?.ToDictionary(d => d.Date) ?? new Dictionary<DateOnly, CalendarDay>();
        if (calendar.TryGetValue(date, out var specialDay) && specialDay.Type != CalendarDayType.Working)
        {
            return 0m;
        }

        if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            return 0m;
        }

        var weekday = (int)date.DayOfWeek;
        var schedule = schedules
            .Where(s => s.EffectiveFrom <= date && (s.EffectiveTo is null || date <= s.EffectiveTo))
            .OrderByDescending(s => s.EffectiveFrom)
            .FirstOrDefault()
            ?? throw new InvalidOperationException($"No work schedule covers {date:yyyy-MM-dd}.");

        var day = schedule.Days.FirstOrDefault(d => d.Weekday == weekday);
        if (day is null)
        {
            return 0m;
        }

        return EngineMath.Round4((decimal)(day.EndTime - day.StartTime).TotalHours);
    }

    public static RangeCostResult CostForRange(
        DateOnly from,
        DateOnly to,
        IReadOnlyList<WorkScheduleRule> schedules,
        IReadOnlyList<CalendarDay>? calendarDays = null)
    {
        if (to < from)
        {
            throw new ArgumentException("Range end cannot be before range start.", nameof(to));
        }

        var total = 0m;
        var workingDays = 0;

        for (var dayNumber = from.DayNumber; dayNumber <= to.DayNumber; dayNumber++)
        {
            var date = DateOnly.FromDayNumber(dayNumber);
            var cost = CostForDate(date, schedules, calendarDays);
            if (cost <= 0)
            {
                continue;
            }

            total = EngineMath.Round4(total + cost);
            workingDays++;
        }

        return new RangeCostResult(total, workingDays);
    }

    public static RangeCostResult CostForRange(
        DateOnly from,
        DateOnly to,
        IReadOnlyList<WorkScheduleRule> schedules) =>
        CostForRange(from, to, schedules, []);

    public static decimal ScheduledHoursForWeekday(
        DateOnly date,
        IReadOnlyList<WorkScheduleRule> schedules)
    {
        if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            return 0m;
        }

        var weekday = (int)date.DayOfWeek;
        var schedule = schedules
            .Where(s => s.EffectiveFrom <= date && (s.EffectiveTo is null || date <= s.EffectiveTo))
            .OrderByDescending(s => s.EffectiveFrom)
            .FirstOrDefault()
            ?? throw new InvalidOperationException($"No work schedule covers {date:yyyy-MM-dd}.");

        var day = schedule.Days.FirstOrDefault(d => d.Weekday == weekday);
        return day is null ? 0m : EngineMath.Round4((decimal)(day.EndTime - day.StartTime).TotalHours);
    }
}
