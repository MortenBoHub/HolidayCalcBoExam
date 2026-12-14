using FluentMigrator;

namespace BoHolidayCalcRepo.repo.Migrations;

[Migration(202612140004)]
public sealed class Migration_202612140004_RequestsLedger : Migration
{
    public override void Up()
    {
        Create.Table("calendar_days")
            .WithColumn("date").AsDate().PrimaryKey()
            .WithColumn("type").AsString(30).NotNullable()
            .WithColumn("label").AsString(200).Nullable();

        Execute.Sql("""
            ALTER TABLE calendar_days
            ADD CONSTRAINT CHK_calendar_days_type
            CHECK (type IN ('Working', 'PublicHoliday', 'CompanyDayOff'));
            """);

        Create.Table("holiday_lots")
            .WithColumn("id").AsGuid().PrimaryKey()
            .WithColumn("employee_id").AsGuid().NotNullable()
            .WithColumn("account").AsString(20).NotNullable()
            .WithColumn("initial_hours").AsDecimal(10, 4).NotNullable()
            .WithColumn("remaining_hours").AsDecimal(10, 4).NotNullable()
            .WithColumn("earned_month").AsDate().NotNullable()
            .WithColumn("usage_start").AsDate().NotNullable()
            .WithColumn("expiry_date").AsDate().NotNullable()
            .WithColumn("version").AsInt32().NotNullable().WithDefaultValue(0);

        Create.Index("UX_holiday_lots_employee_account_month")
            .OnTable("holiday_lots")
            .OnColumn("employee_id").Ascending()
            .OnColumn("account").Ascending()
            .OnColumn("earned_month").Ascending()
            .WithOptions().Unique();

        Execute.Sql("""
            ALTER TABLE holiday_lots
            ADD CONSTRAINT CHK_holiday_lots_account
            CHECK (account IN ('Weeks1To5', 'Week6'));
            """);

        Create.Table("holiday_requests")
            .WithColumn("id").AsGuid().PrimaryKey()
            .WithColumn("employee_id").AsGuid().NotNullable()
            .WithColumn("account").AsString(20).NotNullable()
            .WithColumn("start_date").AsDate().NotNullable()
            .WithColumn("end_date").AsDate().NotNullable()
            .WithColumn("cost_hours").AsDecimal(10, 4).NotNullable()
            .WithColumn("status").AsString(30).NotNullable().WithDefaultValue("Pending")
            .WithColumn("submitted_by").AsGuid().NotNullable()
            .WithColumn("decided_by").AsGuid().Nullable()
            .WithColumn("decision_note").AsString(500).Nullable()
            .WithColumn("is_self_approval").AsBoolean().NotNullable().WithDefaultValue(false)
            .WithColumn("rule_set_version").AsString(50).NotNullable().WithDefaultValue("v1")
            .WithColumn("created_at").AsCustom("timestamptz").NotNullable()
            .WithColumn("decided_at").AsCustom("timestamptz").Nullable()
            .WithColumn("version").AsInt32().NotNullable().WithDefaultValue(0);

        Create.Index("IX_holiday_requests_employee_status")
            .OnTable("holiday_requests")
            .OnColumn("employee_id").Ascending()
            .OnColumn("status").Ascending()
            .OnColumn("start_date").Ascending();

        Execute.Sql("""
            ALTER TABLE holiday_requests
            ADD CONSTRAINT CHK_holiday_requests_account
            CHECK (account IN ('Weeks1To5', 'Week6'));
            """);

        Execute.Sql("""
            ALTER TABLE holiday_requests
            ADD CONSTRAINT CHK_holiday_requests_status
            CHECK (status IN ('Pending', 'Approved', 'Rejected'));
            """);

        Execute.Sql("""
            ALTER TABLE holiday_requests
            ADD CONSTRAINT CHK_holiday_requests_period
            CHECK (end_date >= start_date);
            """);

        Execute.Sql("ALTER TABLE holiday_requests ALTER COLUMN created_at SET DEFAULT now();");

        Create.Table("ledger_entries")
            .WithColumn("id").AsGuid().PrimaryKey()
            .WithColumn("employee_id").AsGuid().NotNullable()
            .WithColumn("request_id").AsGuid().Nullable()
            .WithColumn("account").AsString(20).NotNullable()
            .WithColumn("entry_type").AsString(40).NotNullable()
            .WithColumn("hours").AsDecimal(10, 4).NotNullable()
            .WithColumn("occurred_on").AsDate().NotNullable()
            .WithColumn("created_by").AsGuid().Nullable()
            .WithColumn("rule_set_version").AsString(50).NotNullable().WithDefaultValue("v1")
            .WithColumn("created_at").AsCustom("timestamptz").NotNullable()
            .WithColumn("version").AsInt32().NotNullable().WithDefaultValue(0);

        Create.Index("IX_ledger_entries_employee_date")
            .OnTable("ledger_entries")
            .OnColumn("employee_id").Ascending()
            .OnColumn("occurred_on").Ascending();

        Execute.Sql("""
            ALTER TABLE ledger_entries
            ADD CONSTRAINT CHK_ledger_entries_account
            CHECK (account IN ('Weeks1To5', 'Week6'));
            """);

        Execute.Sql("""
            ALTER TABLE ledger_entries
            ADD CONSTRAINT CHK_ledger_entries_type
            CHECK (entry_type IN ('Accrual', 'Reservation', 'ReservationRelease', 'Usage'));
            """);

        Execute.Sql("ALTER TABLE ledger_entries ALTER COLUMN created_at SET DEFAULT now();");

        Execute.Sql("""
            ALTER TABLE holiday_lots
            ADD CONSTRAINT FK_holiday_lots_employee
            FOREIGN KEY (employee_id) REFERENCES employees(id);
            """);

        Execute.Sql("""
            ALTER TABLE holiday_requests
            ADD CONSTRAINT FK_holiday_requests_employee
            FOREIGN KEY (employee_id) REFERENCES employees(id);
            """);

        Execute.Sql("""
            ALTER TABLE holiday_requests
            ADD CONSTRAINT FK_holiday_requests_submitted_by
            FOREIGN KEY (submitted_by) REFERENCES users(id);
            """);

        Execute.Sql("""
            ALTER TABLE holiday_requests
            ADD CONSTRAINT FK_holiday_requests_decided_by
            FOREIGN KEY (decided_by) REFERENCES users(id);
            """);

        Execute.Sql("""
            ALTER TABLE ledger_entries
            ADD CONSTRAINT FK_ledger_entries_employee
            FOREIGN KEY (employee_id) REFERENCES employees(id);
            """);

        Execute.Sql("""
            ALTER TABLE ledger_entries
            ADD CONSTRAINT FK_ledger_entries_request
            FOREIGN KEY (request_id) REFERENCES holiday_requests(id);
            """);

        Execute.Sql("""
            ALTER TABLE ledger_entries
            ADD CONSTRAINT FK_ledger_entries_created_by
            FOREIGN KEY (created_by) REFERENCES users(id);
            """);
    }

    public override void Down()
    {
        Delete.Table("ledger_entries");
        Delete.Table("holiday_requests");
        Delete.Table("holiday_lots");
        Delete.Table("calendar_days");
    }
}
