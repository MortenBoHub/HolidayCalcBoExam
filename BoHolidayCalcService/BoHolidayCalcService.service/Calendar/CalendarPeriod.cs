namespace BoHolidayCalcService.service.Calendar;

public static class CalendarPeriod
{
    public static CalendarPeriodDto For(int year, CalendarYearMode mode)
    {
        if (mode == CalendarYearMode.CalendarYear)
        {
            return new CalendarPeriodDto(
                year,
                mode,
                new DateOnly(year, 1, 1),
                new DateOnly(year, 12, 31),
                year.ToString());
        }

        return new CalendarPeriodDto(
            year,
            mode,
            new DateOnly(year, 9, 1),
            new DateOnly(year + 1, 8, 31),
            $"{year}/{(year + 1) % 100:00}");
    }
}
