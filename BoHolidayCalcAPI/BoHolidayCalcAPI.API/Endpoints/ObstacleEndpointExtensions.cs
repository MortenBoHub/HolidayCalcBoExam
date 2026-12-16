using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BoHolidayCalcAPI.API.Auth;
using BoHolidayCalcService.service.Common;
using BoHolidayCalcService.service.Obstacles;

namespace BoHolidayCalcAPI.API.Endpoints;

public static class ObstacleEndpointExtensions
{
    public static WebApplication MapObstacleEndpoints(this WebApplication app)
    {
        app.MapGet("/obstacles", async (Guid? employeeId, IObstacleService service, CancellationToken ct) =>
                Results.Ok(await service.GetAsync(employeeId, ct)))
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("GetObstacles");

        app.MapGet("/obstacles/{id:guid}", async (Guid id, IObstacleService service, CancellationToken ct) =>
                Results.Ok(await service.GetByIdAsync(id, ct)))
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("GetObstacle");

        app.MapPost("/obstacles", async (HttpContext context, CreateObstacleRequest request, IObstacleService service, CancellationToken ct) =>
                Results.Created("/obstacles", await service.CreateAsync(request, GetUserId(context), ct)))
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("CreateObstacle");

        app.MapPost("/obstacles/{id:guid}/return-hours", async (Guid id, HttpContext context, ReturnObstacleHoursRequest request, IObstacleService service, CancellationToken ct) =>
                Results.Ok(await service.ReturnHoursAsync(id, request, GetUserId(context), ct)))
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("ReturnObstacleHours");

        app.MapPost("/obstacles/{id:guid}/record-replacement", async (Guid id, HttpContext context, RecordReplacementRequest request, IObstacleService service, CancellationToken ct) =>
                Results.Ok(await service.RecordReplacementAsync(id, request, GetUserId(context), ct)))
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("RecordObstacleReplacement");

        return app;
    }

    private static Guid GetUserId(HttpContext context)
    {
        var value = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? context.User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!Guid.TryParse(value, out var id))
            throw new AppErrorException(401, "User id claim is missing or invalid.");
        return id;
    }
}
