using BoHolidayCalcService.service.Engine;

namespace BoHolidayCalcService.service.Calendar;

public enum CalendarYearMode
{
    HolidayYear,
    CalendarYear,
}

public sealed record CalendarPeriodDto(
    int Year,
    CalendarYearMode Mode,
    DateOnly From,
    DateOnly To,
    string Label);

public sealed record CalendarEmployeeDto(
    Guid Id,
    string FirstName,
    string LastName,
    string OrgEmail,
    Guid DepartmentId);

public sealed record CalendarDepartmentDto(
    Guid Id,
    string Name,
    IReadOnlyList<CalendarEmployeeDto> Employees);

public sealed record CalendarEntryDto(
    Guid RequestId,
    Guid EmployeeId,
    Guid DepartmentId,
    HolidayAccount Account,
    DateOnly From,
    DateOnly To,
    string Status);

public sealed record CalendarDayDto(DateOnly Date, string Type, string? Label);

public sealed record CalendarDto(
    CalendarPeriodDto Period,
    IReadOnlyList<CalendarDepartmentDto> Departments,
    IReadOnlyList<CalendarEntryDto> Approved,
    IReadOnlyList<CalendarEntryDto> Pending,
    IReadOnlyList<CalendarDayDto> Days);
