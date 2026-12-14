using FluentMigrator;

namespace BoHolidayCalcRepo.repo.Migrations;

[Migration(202612140005)]
public sealed class Migration_202612140005_LedgerLotLink : Migration
{
    public override void Up()
    {
        Alter.Table("ledger_entries")
            .AddColumn("lot_id").AsGuid().Nullable();

        Execute.Sql("""
            ALTER TABLE ledger_entries
            ADD CONSTRAINT FK_ledger_entries_lot
            FOREIGN KEY (lot_id) REFERENCES holiday_lots(id);
            """);
    }

    public override void Down()
    {
        Execute.Sql("ALTER TABLE ledger_entries DROP CONSTRAINT IF EXISTS FK_ledger_entries_lot;");
        Delete.Column("lot_id").FromTable("ledger_entries");
    }
}
