using FluentMigrator;

namespace BoHolidayCalcRepo.repo.Migrations;

[Migration(202612150002)]
public sealed class Migration_202612150002_TransferRequests : Migration
{
    public override void Up()
    {
        Create.Table("transfer_requests")
            .WithColumn("id").AsGuid().PrimaryKey()
            .WithColumn("employee_id").AsGuid().NotNullable()
            .WithColumn("account").AsString(20).NotNullable()
            .WithColumn("hours").AsDecimal(10, 4).NotNullable()
            .WithColumn("status").AsString(20).NotNullable()
            .WithColumn("written_agreement").AsBoolean().NotNullable().WithDefaultValue(false)
            .WithColumn("note").AsString(500).Nullable()
            .WithColumn("submitted_by").AsGuid().NotNullable()
            .WithColumn("submitted_at").AsDateTimeOffset().NotNullable()
            .WithColumn("decided_by").AsGuid().Nullable()
            .WithColumn("decided_at").AsDateTimeOffset().Nullable()
            .WithColumn("decision_note").AsString(500).Nullable()
            .WithColumn("is_self_approval").AsBoolean().NotNullable().WithDefaultValue(false)
            .WithColumn("deadline_date").AsDate().NotNullable()
            .WithColumn("target_usage_start").AsDate().NotNullable()
            .WithColumn("target_expiry_date").AsDate().NotNullable()
            .WithColumn("version").AsInt32().NotNullable().WithDefaultValue(1);

        Create.Index("ix_transfer_requests_employee_id")
            .OnTable("transfer_requests")
            .OnColumn("employee_id");

        Execute.Sql("""
            ALTER TABLE ledger_entries DROP CONSTRAINT IF EXISTS CHK_ledger_entries_type;
            ALTER TABLE ledger_entries
            ADD CONSTRAINT CHK_ledger_entries_type
            CHECK (entry_type IN ('Accrual', 'Reservation', 'ReservationRelease', 'Usage', 'Cancellation', 'TransferOut', 'TransferIn'));
            """);
    }

    public override void Down()
    {
        Delete.Table("transfer_requests");
    }
}
