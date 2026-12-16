using System.Security.Claims;
using BoHolidayCalcRepo.repo.Entities;
using BoHolidayCalcService.service.Auth;

namespace BoHolidayCalcAPI.API.Auth;

public static class AuthEndpointExtensions
{
    public const string EmployeePolicy = "Employee";
    public const string AccountantPolicy = "Accountant";
    public const string SystemOwnerPolicy = "SystemOwner";

    public static IServiceCollection AddHolidayCalcAuth(
        this IServiceCollection services,
        Microsoft.Extensions.Configuration.IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

        var key = configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new InvalidOperationException("Jwt:Key must be configured.");
        }

        services.AddAuthentication()
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = configuration["Jwt:Issuer"] ?? "BoHolidayCalc",
                    ValidAudience = configuration["Jwt:Audience"] ?? "BoHolidayCalcClient",
                    IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(
                        System.Text.Encoding.UTF8.GetBytes(key))
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(EmployeePolicy, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim(ClaimTypes.Role, UserRoles.Employee, UserRoles.Accountant, UserRoles.SystemOwner));
            options.AddPolicy(AccountantPolicy, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim(ClaimTypes.Role, UserRoles.Accountant, UserRoles.SystemOwner));
            options.AddPolicy(SystemOwnerPolicy, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim(ClaimTypes.Role, UserRoles.SystemOwner));
        });

        return services;
    }

    public static WebApplication MapAuthEndpoints(this WebApplication app)
    {
        app.MapPost("/auth/login", async (
            LoginRequest request,
            IAuthService auth,
            CancellationToken ct) =>
        {
            var result = await auth.LoginAsync(request, ct);
            return result is null ? Results.Unauthorized() : Results.Ok(result);
        })
        .AllowAnonymous()
        .WithName("Login");

        app.MapGet("/auth/me", async (HttpContext context, IAuthService auth, CancellationToken ct) =>
        {
            var idValue = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? context.User.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub);
            if (!Guid.TryParse(idValue, out var id))
            {
                return Results.Unauthorized();
            }

            var user = await auth.GetUserAsync(id, ct);
            return user is null ? Results.Unauthorized() : Results.Ok(user);
        })
        .RequireAuthorization(EmployeePolicy)
        .WithName("GetCurrentUser");

        app.MapGet("/auth/owner-only", () => Results.Ok("ok"))
            .RequireAuthorization(SystemOwnerPolicy)
            .WithName("OwnerOnlyProbe");

        app.MapGet("/users", async (IAuthService auth, CancellationToken ct) =>
                Results.Ok(await auth.GetUsersAsync(ct)))
            .RequireAuthorization(SystemOwnerPolicy)
            .WithName("GetUsers");

        app.MapPost("/users", async (CreateUserRequest request, IAuthService auth, CancellationToken ct) =>
        {
            var created = await auth.CreateUserAsync(request, ct);
            return Results.Created($"/users/{created.Id}", created);
        })
            .RequireAuthorization(SystemOwnerPolicy)
            .WithName("CreateUser");

        app.MapDelete("/users/{id:guid}", async (Guid id, HttpContext context, IAuthService auth, CancellationToken ct) =>
        {
            var idValue = context.User.FindFirstValue(ClaimTypes.NameIdentifier)
                          ?? context.User.FindFirstValue(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub);
            if (!Guid.TryParse(idValue, out var currentUserId))
            {
                return Results.Unauthorized();
            }

            await auth.DeleteUserAsync(id, currentUserId, ct);
            return Results.NoContent();
        })
            .RequireAuthorization(SystemOwnerPolicy)
            .WithName("DeleteUser");

        return app;
    }
}
