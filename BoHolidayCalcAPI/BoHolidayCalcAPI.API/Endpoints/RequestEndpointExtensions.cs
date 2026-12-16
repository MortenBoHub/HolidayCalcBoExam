using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BoHolidayCalcAPI.API.Auth;
using BoHolidayCalcService.service.Common;
using BoHolidayCalcService.service.Engine;
using BoHolidayCalcService.service.Requests;

namespace BoHolidayCalcAPI.API.Endpoints;

public static class RequestEndpointExtensions
{
    public static WebApplication MapRequestEndpoints(this WebApplication app)
    {
        app.MapPost("/requests/preview", async (
                HttpContext context,
                PreviewRequestDto request,
                IRequestService service,
                CancellationToken ct) =>
            {
                var employeeId = await GetOwnEmployeeIdAsync(context, service, ct);
                return Results.Ok(await service.PreviewAsync(employeeId, request, ct));
            })
            .RequireAuthorization(AuthEndpointExtensions.EmployeePolicy)
            .WithName("PreviewOwnHolidayRequest");

        app.MapPost("/employees/{employeeId:guid}/requests/preview", async (
                Guid employeeId,
                PreviewRequestDto request,
                IRequestService service,
                CancellationToken ct) =>
                Results.Ok(await service.PreviewAsync(employeeId, request, ct)))
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("PreviewEmployeeHolidayRequest");

        app.MapPost("/requests", async (
                HttpContext context,
                SubmitRequestDto request,
                IRequestService service,
                CancellationToken ct) =>
            {
                var employeeId = await GetOwnEmployeeIdAsync(context, service, ct);
                var userId = GetUserId(context);
                var created = await service.SubmitAsync(employeeId, userId, request, ct);
                return Results.Created($"/requests/{created.Id}", created);
            })
            .RequireAuthorization(AuthEndpointExtensions.EmployeePolicy)
            .WithName("SubmitHolidayRequest");

        app.MapGet("/requests", async (
                HttpContext context,
                IRequestService service,
                CancellationToken ct) =>
            {
                var employeeId = await GetOwnEmployeeIdAsync(context, service, ct);
                return Results.Ok(await service.GetRequestsAsync(employeeId, ct));
            })
            .RequireAuthorization(AuthEndpointExtensions.EmployeePolicy)
            .WithName("GetOwnHolidayRequests");

        app.MapGet("/employees/{employeeId:guid}/requests", async (
                Guid employeeId,
                IRequestService service,
                CancellationToken ct) =>
                Results.Ok(await service.GetRequestsAsync(employeeId, ct)))
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("GetEmployeeHolidayRequests");

        app.MapPost("/requests/{id:guid}/approve", async (
                Guid id,
                HttpContext context,
                DecideRequestDto request,
                IRequestService service,
                CancellationToken ct) =>
                Results.Ok(await service.ApproveAsync(id, GetUserId(context), request.Note, ct)))
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("ApproveHolidayRequest");

        app.MapPost("/requests/{id:guid}/reject", async (
                Guid id,
                HttpContext context,
                DecideRequestDto request,
                IRequestService service,
                CancellationToken ct) =>
                Results.Ok(await service.RejectAsync(id, GetUserId(context), request.Note, ct)))
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("RejectHolidayRequest");

        app.MapPost("/requests/{id:guid}/cancel", async (
                Guid id,
                HttpContext context,
                CancelRequestDto request,
                IRequestService service,
                CancellationToken ct) =>
            {
                var employeeId = await GetOwnEmployeeIdAsync(context, service, ct);
                return Results.Ok(await service.RequestCancellationAsync(id, employeeId, request.Reason, ct));
            })
            .RequireAuthorization(AuthEndpointExtensions.EmployeePolicy)
            .WithName("SubmitCancellationRequest");

        app.MapPost("/requests/{id:guid}/cancel/approve", async (
                Guid id,
                HttpContext context,
                DecideCancellationDto request,
                IRequestService service,
                CancellationToken ct) =>
                Results.Ok(await service.DecideCancellationAsync(id, GetUserId(context), true, request.Note, ct)))
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("ApproveCancellationRequest");

        app.MapPost("/requests/{id:guid}/cancel/reject", async (
                Guid id,
                HttpContext context,
                DecideCancellationDto request,
                IRequestService service,
                CancellationToken ct) =>
                Results.Ok(await service.DecideCancellationAsync(id, GetUserId(context), false, request.Note, ct)))
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("RejectCancellationRequest");

        app.MapGet("/balance", async (
                HttpContext context,
                IRequestService service,
                CancellationToken ct) =>
            {
                var employeeId = await GetOwnEmployeeIdAsync(context, service, ct);
                return Results.Ok(await service.GetBalanceAsync(employeeId, ct));
            })
            .RequireAuthorization(AuthEndpointExtensions.EmployeePolicy)
            .WithName("GetOwnBalance");

        app.MapGet("/employees/{employeeId:guid}/balance", async (
                Guid employeeId,
                IRequestService service,
                CancellationToken ct) =>
                Results.Ok(await service.GetBalanceAsync(employeeId, ct)))
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("GetEmployeeBalance");

        app.MapGet("/projection", async (
                HttpContext context,
                DateOnly? asOfDate,
                DateOnly? date,
                IRequestService service,
                IClock clock,
                CancellationToken ct) =>
            {
                var employeeId = await GetOwnEmployeeIdAsync(context, service, ct);
                var effectiveDate = asOfDate ?? date ?? clock.Today;
                return Results.Ok(await service.GetProjectionAsync(employeeId, effectiveDate, ct));
            })
            .RequireAuthorization(AuthEndpointExtensions.EmployeePolicy)
            .WithName("GetOwnProjection");

        app.MapGet("/employees/{employeeId:guid}/projection", async (
                Guid employeeId,
                DateOnly? asOfDate,
                DateOnly? date,
                IRequestService service,
                IClock clock,
                CancellationToken ct) =>
            {
                var effectiveDate = asOfDate ?? date ?? clock.Today;
                return Results.Ok(await service.GetProjectionAsync(employeeId, effectiveDate, ct));
            })
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("GetEmployeeProjection");

        app.MapGet("/ledger", async (
                HttpContext context,
                IRequestService service,
                CancellationToken ct) =>
            {
                var employeeId = await GetOwnEmployeeIdAsync(context, service, ct);
                return Results.Ok(await service.GetLedgerAsync(employeeId, ct));
            })
            .RequireAuthorization(AuthEndpointExtensions.EmployeePolicy)
            .WithName("GetOwnLedger");

        app.MapGet("/employees/{employeeId:guid}/ledger", async (
                Guid employeeId,
                IRequestService service,
                CancellationToken ct) =>
                Results.Ok(await service.GetLedgerAsync(employeeId, ct)))
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("GetEmployeeLedger");

        app.MapGet("/transfers", async (
                HttpContext context,
                IRequestService service,
                CancellationToken ct) =>
            {
                var employeeId = await GetOwnEmployeeIdAsync(context, service, ct);
                return Results.Ok(await service.GetTransfersAsync(employeeId, ct));
            })
            .RequireAuthorization(AuthEndpointExtensions.EmployeePolicy)
            .WithName("GetOwnTransfers");

        app.MapGet("/transfers/pending", async (
                IRequestService service,
                CancellationToken ct) =>
                Results.Ok(await service.GetPendingTransfersAsync(ct)))
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("GetPendingTransfers");

        app.MapPost("/transfers", async (
                HttpContext context,
                SubmitTransferDto request,
                IRequestService service,
                CancellationToken ct) =>
            {
                var employeeId = await GetOwnEmployeeIdAsync(context, service, ct);
                var transfer = await service.SubmitTransferAsync(employeeId, GetUserId(context), request, ct);
                return Results.Created($"/transfers/{transfer.Id}", transfer);
            })
            .RequireAuthorization(AuthEndpointExtensions.EmployeePolicy)
            .WithName("SubmitTransfer");

        app.MapPost("/transfers/{id:guid}/approve", async (
                Guid id,
                HttpContext context,
                DecideTransferDto request,
                IRequestService service,
                CancellationToken ct) =>
                Results.Ok(await service.DecideTransferAsync(id, GetUserId(context), true, request.Note, ct)))
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("ApproveTransfer");

        app.MapPost("/transfers/{id:guid}/reject", async (
                Guid id,
                HttpContext context,
                DecideTransferDto request,
                IRequestService service,
                CancellationToken ct) =>
                Results.Ok(await service.DecideTransferAsync(id, GetUserId(context), false, request.Note, ct)))
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("RejectTransfer");

        app.MapPost("/admin/expire", async (
                HttpContext context,
                Guid? employeeId,
                IRequestService service,
                CancellationToken ct) =>
            {
                var result = await service.ExpireDueLotsAsync(employeeId, GetUserId(context), ct);
                return Results.Ok(result);
            })
            .RequireAuthorization(AuthEndpointExtensions.AccountantPolicy)
            .WithName("ExpireDueLots");

        return app;
    }

    private static async Task<Guid> GetOwnEmployeeIdAsync(
        HttpContext context,
        IRequestService service,
        CancellationToken ct)
    {
        var email = context.User.FindFirstValue(JwtRegisteredClaimNames.Email)
                    ?? context.User.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new AppErrorException(401, "Email claim is missing.");
        }

        return await service.GetEmployeeIdForEmailAsync(email, ct);
    }

    private static Guid GetUserId(HttpContext context)
    {
        var value = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                    ?? context.User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!Guid.TryParse(value, out var id))
        {
            throw new AppErrorException(401, "User id claim is missing or invalid.");
        }

        return id;
    }
}
