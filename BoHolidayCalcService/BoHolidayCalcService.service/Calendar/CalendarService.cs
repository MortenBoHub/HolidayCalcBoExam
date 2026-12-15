using BoHolidayCalcRepo.repo.Entities;
using BoHolidayCalcRepo.repo.Repositories;
using BoHolidayCalcService.service.Engine;
using BoHolidayCalcService.service.Org;

namespace BoHolidayCalcService.service.Calendar;

public interface ICalendarService
{
    Task<CalendarDto> GetCalendarAsync(
        int? year,
        CalendarYearMode mode,
        bool includePending,
        CancellationToken ct = default);
}

public sealed class CalendarService : ICalendarService
{
    private readonly IHolidayLedgerRepository _ledger;
    private readonly IOrgService _org;
    private readonly IClock _clock;

    public CalendarService(
        IHolidayLedgerRepository ledger,
        IOrgService org,
        IClock clock)
    {
        _ledger = ledger;
        _org = org;
        _clock = clock;
    }

    public async Task<CalendarDto> GetCalendarAsync(
        int? year,
        CalendarYearMode mode,
        bool includePending,
        CancellationToken ct = default)
    {
        var selectedYear = year ?? _clock.Today.Year;
        var period = CalendarPeriod.For(selectedYear, mode);

        var departmentsTask = _org.GetDepartmentsAsync(ct);
        var employeesTask = _org.GetEmployeesAsync(ct);
        var requestsTask = _ledger.GetRequestsInRangeAsync(period.From, period.To, ct);
        var daysTask = _ledger.GetCalendarDaysAsync(period.From, period.To, ct);

        await Task.WhenAll(departmentsTask, employeesTask, requestsTask, daysTask);

        var activeDepartments = (await departmentsTask)
            .Where(department => department.IsActive)
            .OrderBy(department => department.Name)
            .ToList();
        var activeEmployees = (await employeesTask)
            .Where(employee => employee.IsActive)
            .ToList();
        var employeeById = activeEmployees.ToDictionary(employee => employee.Id);

        var calendarDepartments = activeDepartments
            .Select(department => new CalendarDepartmentDto(
                department.Id,
                department.Name,
                activeEmployees
                    .Where(employee => employee.DepartmentId == department.Id)
                    .OrderBy(employee => employee.LastName)
                    .ThenBy(employee => employee.FirstName)
                    .Select(employee => new CalendarEmployeeDto(
                        employee.Id,
                        employee.FirstName,
                        employee.LastName,
                        employee.OrgEmail,
                        employee.DepartmentId))
                    .ToList()))
            .Where(department => department.Employees.Count > 0)
            .ToList();

        var entries = (await requestsTask)
            .Where(request => employeeById.ContainsKey(request.EmployeeId))
            .Select(request =>
                ToEntry(request, employeeById[request.EmployeeId].DepartmentId))
            .OrderBy(entry => entry.From)
            .ThenBy(entry => entry.EmployeeId)
            .ToList();

        // A cancellation request does not remove the absence until the accountant approves it.
        var approved = entries
            .Where(entry => RequestStatuses.IsActiveBooking(entry.Status))
            .ToList();
        var pending = includePending
            ? entries.Where(entry => entry.Status == RequestStatuses.Pending).ToList()
            : [];

        var days = (await daysTask)
            .Select(day => new CalendarDayDto(day.Date, day.Type, day.Label))
            .ToList();

        return new CalendarDto(period, calendarDepartments, approved, pending, days);
    }

    private static CalendarEntryDto ToEntry(
        HolidayRequestEntity request,
        Guid departmentId)
    {
        var account = Enum.TryParse<HolidayAccount>(request.Account, out var parsed)
            ? parsed
            : HolidayAccount.Weeks1To5;

        return new CalendarEntryDto(
            request.Id,
            request.EmployeeId,
            departmentId,
            account,
            request.StartDate,
            request.EndDate,
            request.Status);
    }
}
