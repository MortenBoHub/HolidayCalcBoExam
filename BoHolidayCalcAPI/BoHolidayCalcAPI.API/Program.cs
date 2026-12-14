using BoHolidayCalcAPI.API.Auth;
using BoHolidayCalcAPI.API.Endpoints;
using BoHolidayCalcRepo.repo.Migrations;
using BoHolidayCalcRepo.repo.Repositories;
using BoHolidayCalcService.service.Auth;
using BoHolidayCalcService.service.Common;
using BoHolidayCalcService.service.Org;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Connection string 'ConnectionStrings:Default' is not configured.");
}

builder.Services.AddOpenApi();
builder.Services.AddHolidayCalcMigrations(connectionString);

builder.Services.AddSingleton<IUserRepository>(_ => new UserRepository(connectionString));
builder.Services.AddSingleton<IDepartmentRepository>(_ => new DepartmentRepository(connectionString));
builder.Services.AddSingleton<IEmployeeRepository>(_ => new EmployeeRepository(connectionString));
builder.Services.AddSingleton<IWorkScheduleRepository>(_ => new WorkScheduleRepository(connectionString));

builder.Services.AddSingleton<IAuthService>(sp => new AuthService(
    sp.GetRequiredService<IUserRepository>(),
    sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<JwtOptions>>(),
    builder.Configuration["OrgEmailDomain"]));

builder.Services.AddSingleton<IOrgService>(sp => new OrgService(
    sp.GetRequiredService<IDepartmentRepository>(),
    sp.GetRequiredService<IEmployeeRepository>(),
    sp.GetRequiredService<IWorkScheduleRepository>(),
    sp.GetRequiredService<IUserRepository>(),
    builder.Configuration["OrgEmailDomain"]));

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

app.UseAuthentication();
app.UseAuthorization();
app.UseHttpsRedirection();

app.MapAuthEndpoints();
app.MapOrgEndpoints();
app.MapHealthChecks("/health");

app.Run();
