using FluentMigrator;

namespace BoHolidayCalcRepo.repo.Migrations;

[Migration(202612150003)]
public sealed class Migration_202612150003_ScheduleConversion : Migration
{
    public override void Up()
    {
        Execute.Sql("""
            ALTER TABLE ledger_entries DROP CONSTRAINT IF EXISTS CHK_ledger_entries_type;
            ALTER TABLE ledger_entries
            ADD CONSTRAINT CHK_ledger_entries_type
            CHECK (entry_type IN ('Accrual', 'Reservation', 'ReservationRelease', 'Usage', 'Cancellation', 'TransferOut', 'TransferIn', 'ScheduleChangeAdjustment'));
            """);
    }

    public override void Down()
    {
        Execute.Sql("""
            ALTER TABLE ledger_entries DROP CONSTRAINT IF EXISTS CHK_ledger_entries_type;
            ALTER TABLE ledger_entries
            ADD CONSTRAINT CHK_ledger_entries_type
            CHECK (entry_type IN ('Accrual', 'Reservation', 'ReservationRelease', 'Usage', 'Cancellation', 'TransferOut', 'TransferIn'));
            """);
    }
}
