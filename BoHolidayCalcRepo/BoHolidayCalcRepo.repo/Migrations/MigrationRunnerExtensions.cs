using FluentMigrator.Runner;
using Microsoft.Extensions.DependencyInjection;

namespace BoHolidayCalcRepo.repo.Migrations;

public static class MigrationRunnerExtensions
{
    public static IServiceCollection AddHolidayCalcMigrations(this IServiceCollection services, string connectionString)
    {
        services.AddFluentMigratorCore()
            .ConfigureRunner(rb => rb
                .AddPostgres()
                .WithGlobalConnectionString(connectionString)
                .ScanIn(typeof(Migration_202612140001_InitialBaseline).Assembly).For.Migrations())
            .AddLogging(lb => lb.AddFluentMigratorConsole());

        return services;
    }

    public static IServiceProvider ApplyHolidayCalcMigrations(this IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();
        runner.MigrateUp();
        return serviceProvider;
    }
}
