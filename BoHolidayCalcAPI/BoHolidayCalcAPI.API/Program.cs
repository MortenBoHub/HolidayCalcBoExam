using BoHolidayCalcAPI.API.Auth;
using BoHolidayCalcRepo.repo.Migrations;
using BoHolidayCalcRepo.repo.Repositories;
using BoHolidayCalcService.service.Auth;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Connection string 'ConnectionStrings:Default' is not configured.");
}

builder.Services.AddOpenApi();
builder.Services.AddHolidayCalcMigrations(connectionString);

builder.Services.AddSingleton<IUserRepository>(_ => new UserRepository(connectionString));
builder.Services.AddSingleton<IAuthService>(sp => new AuthService(
    sp.GetRequiredService<IUserRepository>(),
    sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<JwtOptions>>(),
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
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthentication();
app.UseAuthorization();
app.UseHttpsRedirection();

app.MapAuthEndpoints();
app.MapHealthChecks("/health");

app.Run();
