using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using BoHolidayCalcAPI.API.Auth;
using BoHolidayCalcService.service.Org;

namespace BoHolidayCalcAPI.API.Endpoints;

public static class OrgEndpointExtensions
{
    public static WebApplication MapOrgEndpoints(this WebApplication app)
    {
        app.MapGet("/departments", async (IOrgService service, CancellationToken ct) =>
                Results.Ok(await service.GetDepartmentsAsync(ct)))
            .RequireAuthorization(AuthEndpointExtensions.EmployeePolicy)
            .WithName("GetDepartments");

        app.MapPost("/departments", async (CreateDepartmentRequest request, IOrgService service, CancellationToken ct) =>
            {
                var department = await service.CreateDepartmentAsync(request, ct);
                return Results.Created($"/departments/{department.Id}", department);
            })
            .RequireAuthorization(AuthEndpointExtensions.SystemOwnerPolicy)
            .WithName("CreateDepartment");

        app.MapGet("/employees", async (IOrgService service, CancellationToken ct) =>
                Results.Ok(await service.GetEmployeesAsync(ct)))
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("GetEmployees");

        app.MapGet("/employees/{id:guid}", async (Guid id, IOrgService service, CancellationToken ct) =>
            {
                var employee = await service.GetEmployeeAsync(id, ct);
                return employee is null ? Results.NotFound() : Results.Ok(employee);
            })
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("GetEmployee");

        app.MapPost("/employees", async (
                HttpContext context,
                CreateEmployeeRequest request,
                IOrgService service,
                CancellationToken ct) =>
            {
                var employee = await service.CreateEmployeeAsync(request, GetUserId(context), ct);
                return Results.Created($"/employees/{employee.Id}", employee);
            })
            .RequireAuthorization(AuthEndpointExtensions.SystemOwnerPolicy)
            .WithName("CreateEmployee");

        app.MapPut("/employees/{id:guid}", async (
                Guid id,
                UpdateEmployeeRequest request,
                IOrgService service,
                CancellationToken ct) =>
            {
                var employee = await service.UpdateEmployeeAsync(id, request, ct);
                return Results.Ok(employee);
            })
            .RequireAuthorization(AuthEndpointExtensions.SystemOwnerPolicy)
            .WithName("UpdateEmployee");

        app.MapGet("/employees/{id:guid}/schedules", async (
                Guid id,
                IOrgService service,
                CancellationToken ct) =>
                Results.Ok(await service.GetSchedulesAsync(id, ct)))
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("GetEmployeeSchedules");

        app.MapPost("/employees/{id:guid}/schedules", async (
                Guid id,
                HttpContext context,
                WorkScheduleInput request,
                IOrgService service,
                CancellationToken ct) =>
            {
                var schedule = await service.CreateScheduleAsync(id, request, GetUserId(context), ct);
                return Results.Created($"/employees/{id}/schedules/{schedule.Id}", schedule);
            })
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("CreateEmployeeSchedule");

        return app;
    }

    private static Guid? GetUserId(HttpContext context)
    {
        var value = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? context.User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(value, out var id) ? id : null;
    }
}
