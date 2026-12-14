using FluentMigrator;

namespace BoHolidayCalcRepo.repo.Migrations;

[Migration(202612140001)]
public sealed class Migration_202612140001_InitialBaseline : Migration
{
    public override void Up()
    {
        // Baseline migration to verify the migration pipeline.
        // Domain tables are added in later sprints.
    }

    public override void Down()
    {
        // Nothing to revert for the baseline migration.
    }
}
