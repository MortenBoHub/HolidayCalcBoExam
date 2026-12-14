using BoHolidayCalcAPI.API.Auth;
using BoHolidayCalcRepo.repo.Entities;
using BoHolidayCalcService.service.Calendar;

namespace BoHolidayCalcAPI.API.Endpoints;

public static class CalendarEndpointExtensions
{
    public static WebApplication MapCalendarEndpoints(this WebApplication app)
    {
        app.MapGet("/calendar", async (
                HttpContext context,
                ICalendarService service,
                int? year,
                string? mode,
                CancellationToken ct) =>
            {
                var calendarMode = string.Equals(
                    mode,
                    "calendar",
                    StringComparison.OrdinalIgnoreCase)
                    ? CalendarYearMode.CalendarYear
                    : CalendarYearMode.HolidayYear;

                var includePending =
                    context.User.IsInRole(UserRoles.Accountant) ||
                    context.User.IsInRole(UserRoles.SystemOwner);

                return Results.Ok(await service.GetCalendarAsync(
                    year,
                    calendarMode,
                    includePending,
                    ct));
            })
            .RequireAuthorization(AuthEndpointExtensions.EmployeePolicy)
            .WithName("GetCalendar");

        return app;
    }
}
