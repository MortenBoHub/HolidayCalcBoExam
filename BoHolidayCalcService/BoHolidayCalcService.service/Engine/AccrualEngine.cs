namespace BoHolidayCalcService.service.Engine;

public static class AccrualEngine
{
    public const decimal FullTimeAnnualHoursWeeks1To5 = 185m;
    public const decimal FullTimeAnnualHoursWeek6 = 37m;

    public static decimal AnnualFullTimeHours(HolidayAccount account) => account switch
    {
        HolidayAccount.Weeks1To5 => FullTimeAnnualHoursWeeks1To5,
        HolidayAccount.Week6 => FullTimeAnnualHoursWeek6,
        _ => throw new ArgumentOutOfRangeException(nameof(account), account, "Unknown holiday account.")
    };

    public static IReadOnlyList<AccrualEntry> ForYear(int year, HolidayAccount account, decimal annualHours)
    {
        ValidateYear(year);
        ValidateAnnualHours(annualHours);

        var monthly = EngineMath.Round4(annualHours / 12m);
        var result = new List<AccrualEntry>(12);
        var allocated = 0m;

        for (var month = 1; month <= 12; month++)
        {
            var hours = month == 12
                ? EngineMath.Round4(annualHours - allocated)
                : monthly;

            result.Add(new AccrualEntry(new DateOnly(year, month, 1), hours, account));
            allocated = EngineMath.Round4(allocated + hours);
        }

        return result;
    }

    public static IReadOnlyList<AccrualEntry> ForHolidayYear(
        int startYear,
        HolidayAccount account,
        decimal annualHours)
    {
        ValidateYear(startYear);
        ValidateYear(startYear + 1);
        ValidateAnnualHours(annualHours);

        if (account != HolidayAccount.Weeks1To5)
        {
            throw new ArgumentOutOfRangeException(
                nameof(account),
                account,
                "Holiday-year accrual is only defined for the Weeks 1-5 account.");
        }

        var monthly = EngineMath.Round4(annualHours / 12m);
        var result = new List<AccrualEntry>(12);
        var allocated = 0m;

        for (var i = 0; i < 12; i++)
        {
            var monthIndex = (8 + i) % 12 + 1;
            var year = startYear + (8 + i) / 12;
            var hours = i == 11 ? EngineMath.Round4(annualHours - allocated) : monthly;

            result.Add(new AccrualEntry(new DateOnly(year, monthIndex, 1), hours, account));
            allocated = EngineMath.Round4(allocated + hours);
        }

        return result;
    }

    public static IReadOnlyList<AccrualEntry> ForEmploymentYear(
        int year,
        DateOnly employmentStart,
        DateOnly? employmentEnd,
        HolidayAccount account,
        decimal fullTimeAnnualHours)
    {
        ValidateYear(year);
        ValidateAnnualHours(fullTimeAnnualHours);

        var yearStart = new DateOnly(year, 1, 1);
        var yearEnd = new DateOnly(year, 12, 31);
        var start = employmentStart > yearStart ? employmentStart : yearStart;
        var end = employmentEnd is null || employmentEnd > yearEnd ? yearEnd : employmentEnd.Value;

        if (end < start)
        {
            return [];
        }

        var daysInYear = (yearEnd.DayNumber - yearStart.DayNumber) + 1;
        var employedDaysInYear = (end.DayNumber - start.DayNumber) + 1;
        var annualHours = EngineMath.Round4(fullTimeAnnualHours * employedDaysInYear / daysInYear);

        var months = Enumerable.Range(1, 12)
            .Select(month =>
            {
                var monthStart = new DateOnly(year, month, 1);
                var monthEnd = new DateOnly(year, month, DateTime.DaysInMonth(year, month));
                var from = start > monthStart ? start : monthStart;
                var to = end < monthEnd ? end : monthEnd;
                var days = from <= to ? (to.DayNumber - from.DayNumber) + 1 : 0;
                return (Month: month, Days: days);
            })
            .Where(x => x.Days > 0)
            .ToList();

        var result = new List<AccrualEntry>(months.Count);
        var allocated = 0m;

        for (var i = 0; i < months.Count; i++)
        {
            var item = months[i];
            var hours = i == months.Count - 1
                ? EngineMath.Round4(annualHours - allocated)
                : EngineMath.Round4(annualHours * item.Days / employedDaysInYear);

            result.Add(new AccrualEntry(new DateOnly(year, item.Month, 1), hours, account));
            allocated = EngineMath.Round4(allocated + hours);
        }

        return result;
    }

    public static IReadOnlyList<AccrualEntry> Through(IReadOnlyList<AccrualEntry> entries, DateOnly date)
    {
        var firstOfMonth = new DateOnly(date.Year, date.Month, 1);
        return entries.Where(e => e.EarnedMonth <= firstOfMonth).ToArray();
    }

    private static void ValidateYear(int year)
    {
        if (year < 1 || year > 9999)
        {
            throw new ArgumentOutOfRangeException(nameof(year), year, "Year must be between 1 and 9999.");
        }
    }

    private static void ValidateAnnualHours(decimal annualHours)
    {
        if (annualHours < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(annualHours), annualHours, "Annual hours cannot be negative.");
        }
    }
}
