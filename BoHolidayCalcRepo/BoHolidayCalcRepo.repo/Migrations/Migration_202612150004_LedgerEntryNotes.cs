using FluentMigrator;

namespace BoHolidayCalcRepo.repo.Migrations;

[Migration(202612150004)]
public sealed class Migration_202612150004_LedgerEntryNotes : Migration
{
    public override void Up()
    {
        Alter.Table("ledger_entries")
            .AddColumn("note").AsString(500).Nullable();
    }

    public override void Down()
    {
        Delete.Column("note").FromTable("ledger_entries");
    }
}
