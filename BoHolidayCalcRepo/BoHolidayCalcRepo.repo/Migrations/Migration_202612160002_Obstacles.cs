using FluentMigrator;

namespace BoHolidayCalcRepo.repo.Migrations;

[Migration(202612160002)]
public sealed class Migration_202612160002_Obstacles : Migration
{
    public override void Up()
    {
        Execute.Sql("""
            ALTER TABLE ledger_entries DROP CONSTRAINT IF EXISTS CHK_ledger_entries_type;
            ALTER TABLE ledger_entries
            ADD CONSTRAINT CHK_ledger_entries_type
            CHECK (entry_type IN ('Accrual', 'Reservation', 'ReservationRelease', 'Usage', 'Cancellation', 'TransferOut', 'TransferIn', 'ScheduleChangeAdjustment', 'Expiry', 'Adjustment'));
            """);

        Create.Table("obstacles")
            .WithColumn("id").AsGuid().PrimaryKey()
            .WithColumn("employee_id").AsGuid().NotNullable().ForeignKey("employees", "id")
            .WithColumn("request_id").AsGuid().Nullable().ForeignKey("holiday_requests", "id")
            .WithColumn("type").AsString(50).NotNullable()
            .WithColumn("start_date").AsDate().NotNullable()
            .WithColumn("end_date").AsDate().NotNullable()
            .WithColumn("documented").AsBoolean().NotNullable().WithDefaultValue(false)
            .WithColumn("cost_bearer").AsString(50).NotNullable()
            .WithColumn("replacement_hours").AsDecimal(10, 4).NotNullable().WithDefaultValue(0)
            .WithColumn("returned_hours").AsDecimal(10, 4).NotNullable().WithDefaultValue(0)
            .WithColumn("status").AsString(30).NotNullable()
            .WithColumn("note").AsString(500).Nullable()
            .WithColumn("created_by").AsGuid().Nullable().ForeignKey("users", "id")
            .WithColumn("created_at").AsDateTimeOffset().NotNullable()
            .WithColumn("updated_by").AsGuid().Nullable().ForeignKey("users", "id")
            .WithColumn("updated_at").AsDateTimeOffset().Nullable();

        Create.Index("ix_obstacles_employee_id").OnTable("obstacles").OnColumn("employee_id");

        Create.Table("obstacle_audit")
            .WithColumn("id").AsGuid().PrimaryKey()
            .WithColumn("obstacle_id").AsGuid().NotNullable().ForeignKey("obstacles", "id")
            .WithColumn("action").AsString(50).NotNullable()
            .WithColumn("actor_user_id").AsGuid().Nullable().ForeignKey("users", "id")
            .WithColumn("details").AsString(1000).Nullable()
            .WithColumn("created_at").AsDateTimeOffset().NotNullable();
    }

    public override void Down()
    {
        Delete.Table("obstacle_audit");
        Delete.Table("obstacles");

        Execute.Sql("""
            ALTER TABLE ledger_entries DROP CONSTRAINT IF EXISTS CHK_ledger_entries_type;
            ALTER TABLE ledger_entries
            ADD CONSTRAINT CHK_ledger_entries_type
            CHECK (entry_type IN ('Accrual', 'Reservation', 'ReservationRelease', 'Usage', 'Cancellation', 'TransferOut', 'TransferIn', 'ScheduleChangeAdjustment', 'Expiry'));
            """);
    }
}
