using BoHolidayCalcAPI.API.Auth;
using BoHolidayCalcService.service.Rules;

namespace BoHolidayCalcAPI.API.Endpoints;

public static class RulesEndpointExtensions
{
    public static WebApplication MapRulesEndpoints(this WebApplication app)
    {
        app.MapGet("/presets", async (IRulesService service, CancellationToken ct) =>
                Results.Ok(await service.GetPresetsAsync(ct)))
            .RequireAuthorization(AuthEndpointExtensions.EmployeePolicy)
            .WithName("GetPresets");

        app.MapGet("/rule-sets", async (IRulesService service, CancellationToken ct) =>
                Results.Ok(await service.GetRuleSetsAsync(ct)))
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("GetRuleSets");

        app.MapPost("/rule-sets", async (CreateRuleSetRequest request, IRulesService service, CancellationToken ct) =>
                Results.Created("/rule-sets", await service.CreateRuleSetAsync(request, ct)))
            .RequireAuthorization(AuthEndpointExtensions.SystemOwnerPolicy)
            .WithName("CreateRuleSet");

        app.MapGet("/rule-sets/{id:guid}/parameters", async (Guid id, IRulesService service, CancellationToken ct) =>
                Results.Ok(await service.GetParametersAsync(id, ct)))
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("GetRuleSetParameters");

        app.MapPost("/rule-sets/{id:guid}/parameters", async (Guid id, AddRuleParameterRequest request, IRulesService service, CancellationToken ct) =>
                Results.Created($"/rule-sets/{id}/parameters", await service.AddParameterAsync(id, request, ct)))
            .RequireAuthorization(AuthEndpointExtensions.SystemOwnerPolicy)
            .WithName("AddRuleSetParameter");

        app.MapGet("/calendar-days", async (int? year, IRulesService service, CancellationToken ct) =>
                Results.Ok(await service.GetCalendarDaysAsync(year, ct)))
            .RequireAuthorization(AuthEndpointExtensions.EmployeePolicy)
            .WithName("GetCalendarDays");

        app.MapPost("/calendar-days", async (UpsertCalendarDayRequest request, IRulesService service, CancellationToken ct) =>
                Results.Ok(await service.UpsertCalendarDayAsync(request, ct)))
            .RequireAuthorization(AuthEndpointExtensions.SystemOwnerPolicy)
            .WithName("UpsertCalendarDay");

        app.MapDelete("/calendar-days/{date}", async (DateOnly date, IRulesService service, CancellationToken ct) =>
            {
                await service.DeleteCalendarDayAsync(date, ct);
                return Results.NoContent();
            })
            .RequireAuthorization(AuthEndpointExtensions.SystemOwnerPolicy)
            .WithName("DeleteCalendarDay");

        return app;
    }
}
