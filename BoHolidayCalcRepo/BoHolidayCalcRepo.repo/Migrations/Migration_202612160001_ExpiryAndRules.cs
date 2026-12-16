using FluentMigrator;

namespace BoHolidayCalcRepo.repo.Migrations;

[Migration(202612160001)]
public sealed class Migration_202612160001_ExpiryAndRules : Migration
{
    public override void Up()
    {
        Execute.Sql("""
            ALTER TABLE ledger_entries DROP CONSTRAINT IF EXISTS CHK_ledger_entries_type;
            ALTER TABLE ledger_entries
            ADD CONSTRAINT CHK_ledger_entries_type
            CHECK (entry_type IN ('Accrual', 'Reservation', 'ReservationRelease', 'Usage', 'Cancellation', 'TransferOut', 'TransferIn', 'ScheduleChangeAdjustment', 'Expiry'));
            """);

        Create.Table("rule_sets")
            .WithColumn("id").AsGuid().PrimaryKey()
            .WithColumn("name").AsString(100).NotNullable()
            .WithColumn("preset_key").AsString(100).Nullable()
            .WithColumn("is_active").AsBoolean().NotNullable().WithDefaultValue(true)
            .WithColumn("created_at").AsDateTimeOffset().NotNullable();

        Create.Table("rule_parameters")
            .WithColumn("id").AsGuid().PrimaryKey()
            .WithColumn("rule_set_id").AsGuid().NotNullable().ForeignKey("rule_sets", "id")
            .WithColumn("key").AsString(100).NotNullable()
            .WithColumn("value").AsString(200).NotNullable()
            .WithColumn("effective_from").AsDate().NotNullable();

        Create.Index("ux_rule_parameters_set_key_effective")
            .OnTable("rule_parameters")
            .OnColumn("rule_set_id").Ascending()
            .OnColumn("key").Ascending()
            .OnColumn("effective_from").Ascending()
            .WithOptions().Unique();

        Create.Table("presets")
            .WithColumn("key").AsString(100).PrimaryKey()
            .WithColumn("name").AsString(150).NotNullable();

        Create.Table("preset_parameters")
            .WithColumn("id").AsGuid().PrimaryKey()
            .WithColumn("preset_key").AsString(100).NotNullable().ForeignKey("presets", "key")
            .WithColumn("key").AsString(100).NotNullable()
            .WithColumn("value").AsString(200).NotNullable();

        Create.Index("ux_preset_parameters_key")
            .OnTable("preset_parameters")
            .OnColumn("preset_key").Ascending()
            .OnColumn("key").Ascending()
            .WithOptions().Unique();
    }

    public override void Down()
    {
        Delete.Table("preset_parameters");
        Delete.Table("presets");
        Delete.Table("rule_parameters");
        Delete.Table("rule_sets");

        Execute.Sql("""
            ALTER TABLE ledger_entries DROP CONSTRAINT IF EXISTS CHK_ledger_entries_type;
            ALTER TABLE ledger_entries
            ADD CONSTRAINT CHK_ledger_entries_type
            CHECK (entry_type IN ('Accrual', 'Reservation', 'ReservationRelease', 'Usage', 'Cancellation', 'TransferOut', 'TransferIn', 'ScheduleChangeAdjustment'));
            """);
    }
}
