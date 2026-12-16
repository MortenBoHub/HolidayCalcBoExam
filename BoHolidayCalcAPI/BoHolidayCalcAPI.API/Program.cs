using System.Text.Json.Serialization;
using BoHolidayCalcAPI.API.Auth;
using BoHolidayCalcAPI.API.Endpoints;
using BoHolidayCalcRepo.repo.Migrations;
using BoHolidayCalcRepo.repo.Repositories;
using BoHolidayCalcService.service.Auth;
using BoHolidayCalcService.service.Calendar;
using BoHolidayCalcService.service.Common;
using BoHolidayCalcService.service.Engine;
using BoHolidayCalcService.service.Org;
using BoHolidayCalcService.service.Requests;
using BoHolidayCalcService.service.Rules;
using BoHolidayCalcService.service.Obstacles;

var builder = WebApplication.CreateBuilder(args);

var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Connection string 'ConnectionStrings:Default' is not configured.");
}

builder.Services.AddOpenApi();
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
if (allowedOrigins is null || allowedOrigins.Length == 0)
{
    var raw = builder.Configuration["Cors:AllowedOrigins"];
    allowedOrigins = string.IsNullOrWhiteSpace(raw)
        ? ["http://localhost:5173", "http://localhost:5174", "http://127.0.0.1:5173", "http://127.0.0.1:5174"]
        : raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}

builder.Services.AddCors(options => options.AddPolicy("Client", policy => policy
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()));
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});
builder.Services.AddHolidayCalcMigrations(connectionString);

builder.Services.AddSingleton<IUserRepository>(_ => new UserRepository(connectionString));
builder.Services.AddSingleton<IDepartmentRepository>(_ => new DepartmentRepository(connectionString));
builder.Services.AddSingleton<IEmployeeRepository>(_ => new EmployeeRepository(connectionString));
builder.Services.AddSingleton<IWorkScheduleRepository>(_ => new WorkScheduleRepository(connectionString));
builder.Services.AddSingleton<IHolidayLedgerRepository>(_ => new HolidayLedgerRepository(connectionString));
builder.Services.AddSingleton<IRulesRepository>(_ => new RulesRepository(connectionString));
builder.Services.AddSingleton<IObstacleRepository>(_ => new ObstacleRepository(connectionString));
builder.Services.AddSingleton<IClock, SystemClock>();

builder.Services.AddSingleton<IAuthService>(sp => new AuthService(
    sp.GetRequiredService<IUserRepository>(),
    sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<JwtOptions>>(),
    builder.Configuration["OrgEmailDomain"]));

builder.Services.AddSingleton<IOrgService>(sp => new OrgService(
    sp.GetRequiredService<IDepartmentRepository>(),
    sp.GetRequiredService<IEmployeeRepository>(),
    sp.GetRequiredService<IWorkScheduleRepository>(),
    sp.GetRequiredService<IUserRepository>(),
    sp.GetRequiredService<IRequestService>(),
    builder.Configuration["OrgEmailDomain"]));

builder.Services.AddSingleton<IRulesService>(sp => new RulesService(
    sp.GetRequiredService<IRulesRepository>(),
    sp.GetRequiredService<IHolidayLedgerRepository>()));

builder.Services.AddSingleton<IObstacleService>(sp => new ObstacleService(
    sp.GetRequiredService<IObstacleRepository>(),
    sp.GetRequiredService<IEmployeeRepository>(),
    sp.GetRequiredService<IHolidayLedgerRepository>(),
    sp.GetRequiredService<IClock>()));

builder.Services.AddSingleton<IRequestService>(sp => new RequestService(
    sp.GetRequiredService<IEmployeeRepository>(),
    sp.GetRequiredService<IUserRepository>(),
    sp.GetRequiredService<IWorkScheduleRepository>(),
    sp.GetRequiredService<IHolidayLedgerRepository>(),
    sp.GetRequiredService<IClock>(),
    allowTransfer: false,
    rules: sp.GetRequiredService<IRulesService>()));

builder.Services.AddSingleton<ICalendarService>(sp => new CalendarService(
    sp.GetRequiredService<IHolidayLedgerRepository>(),
    sp.GetRequiredService<IOrgService>(),
    sp.GetRequiredService<IClock>()));

builder.Services.AddHolidayCalcAuth(builder.Configuration);

builder.Services.AddHealthChecks()
    .AddNpgSql(connectionString, name: "postgres");

var app = builder.Build();

app.Services.ApplyHolidayCalcMigrations();

using (var scope = app.Services.CreateScope())
{
    var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
    await auth.SeedDemoUsersAsync();

    var org = scope.ServiceProvider.GetRequiredService<IOrgService>();
    await org.SeedAsync();

    var rules = scope.ServiceProvider.GetRequiredService<IRulesService>();
    await rules.SeedAsync();
}

app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (AppErrorException ex)
    {
        await Results.Problem(title: ex.Message, statusCode: ex.StatusCode).ExecuteAsync(context);
    }
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors("Client");
app.UseAuthentication();
app.UseAuthorization();
if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PORT")))
{
    app.UseHttpsRedirection();
}

app.MapAuthEndpoints();
app.MapOrgEndpoints();
app.MapRequestEndpoints();
app.MapCalendarEndpoints();
app.MapRulesEndpoints();
app.MapObstacleEndpoints();
app.MapHealthChecks("/health");

app.Run();

public partial class Program { }
