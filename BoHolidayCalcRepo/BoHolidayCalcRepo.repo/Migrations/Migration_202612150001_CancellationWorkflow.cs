using FluentMigrator;

namespace BoHolidayCalcRepo.repo.Migrations;

[Migration(202612150001)]
public sealed class Migration_202612150001_CancellationWorkflow : Migration
{
    public override void Up()
    {
        Alter.Table("holiday_requests")
            .AddColumn("cancellation_requested_at").AsCustom("timestamptz").Nullable()
            .AddColumn("cancellation_reason").AsString(1000).Nullable()
            .AddColumn("cancellation_decided_at").AsCustom("timestamptz").Nullable()
            .AddColumn("cancellation_decided_by").AsGuid().Nullable()
            .AddColumn("cancellation_decision_note").AsString(500).Nullable()
            .AddColumn("cancellation_is_self_approval").AsBoolean().NotNullable().WithDefaultValue(false)
            .AddColumn("cancelled_at").AsCustom("timestamptz").Nullable();

        Execute.Sql("""
            ALTER TABLE holiday_requests DROP CONSTRAINT IF EXISTS CHK_holiday_requests_status;
            ALTER TABLE holiday_requests
            ADD CONSTRAINT CHK_holiday_requests_status
            CHECK (status IN ('Pending', 'Approved', 'Rejected', 'CancellationPending', 'Cancelled'));
            """);

        Execute.Sql("""
            ALTER TABLE ledger_entries DROP CONSTRAINT IF EXISTS CHK_ledger_entries_type;
            ALTER TABLE ledger_entries
            ADD CONSTRAINT CHK_ledger_entries_type
            CHECK (entry_type IN ('Accrual', 'Reservation', 'ReservationRelease', 'Usage', 'Cancellation'));
            """);

        Execute.Sql("""
            ALTER TABLE holiday_requests
            ADD CONSTRAINT FK_holiday_requests_cancellation_decided_by
            FOREIGN KEY (cancellation_decided_by) REFERENCES users(id);
            """);
    }

    public override void Down()
    {
        Execute.Sql("ALTER TABLE holiday_requests DROP CONSTRAINT IF EXISTS FK_holiday_requests_cancellation_decided_by;");

        Execute.Sql("""
            ALTER TABLE holiday_requests DROP CONSTRAINT IF EXISTS CHK_holiday_requests_status;
            ALTER TABLE holiday_requests
            ADD CONSTRAINT CHK_holiday_requests_status
            CHECK (status IN ('Pending', 'Approved', 'Rejected'));
            """);

        Execute.Sql("""
            ALTER TABLE ledger_entries DROP CONSTRAINT IF EXISTS CHK_ledger_entries_type;
            ALTER TABLE ledger_entries
            ADD CONSTRAINT CHK_ledger_entries_type
            CHECK (entry_type IN ('Accrual', 'Reservation', 'ReservationRelease', 'Usage'));
            """);

        Delete.Column("cancelled_at").FromTable("holiday_requests");
        Delete.Column("cancellation_is_self_approval").FromTable("holiday_requests");
        Delete.Column("cancellation_decision_note").FromTable("holiday_requests");
        Delete.Column("cancellation_decided_by").FromTable("holiday_requests");
        Delete.Column("cancellation_decided_at").FromTable("holiday_requests");
        Delete.Column("cancellation_reason").FromTable("holiday_requests");
        Delete.Column("cancellation_requested_at").FromTable("holiday_requests");
    }
}
