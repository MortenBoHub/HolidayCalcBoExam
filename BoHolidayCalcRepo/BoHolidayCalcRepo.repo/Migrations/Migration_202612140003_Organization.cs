using FluentMigrator;

namespace BoHolidayCalcRepo.repo.Migrations;

[Migration(202612140003)]
public sealed class Migration_202612140003_Organization : Migration
{
    public override void Up()
    {
        Create.Table("departments")
            .WithColumn("id").AsGuid().PrimaryKey()
            .WithColumn("name").AsString(200).NotNullable().Unique()
            .WithColumn("is_active").AsBoolean().NotNullable().WithDefaultValue(true);

        Create.Table("employees")
            .WithColumn("id").AsGuid().PrimaryKey()
            .WithColumn("first_name").AsString(200).NotNullable()
            .WithColumn("last_name").AsString(200).NotNullable()
            .WithColumn("org_email").AsString(320).NotNullable().Unique()
            .WithColumn("department_id").AsGuid().NotNullable()
            .WithColumn("employment_type").AsString(50).NotNullable()
            .WithColumn("employment_start").AsDate().NotNullable()
            .WithColumn("employment_end").AsDate().Nullable()
            .WithColumn("is_active").AsBoolean().NotNullable().WithDefaultValue(true);

        Create.Table("work_schedules")
            .WithColumn("id").AsGuid().PrimaryKey()
            .WithColumn("employee_id").AsGuid().NotNullable()
            .WithColumn("effective_from").AsDate().NotNullable()
            .WithColumn("effective_to").AsDate().Nullable()
            .WithColumn("label").AsString(200).NotNullable()
            .WithColumn("created_by").AsGuid().Nullable();

        Create.Table("work_schedule_days")
            .WithColumn("id").AsGuid().PrimaryKey()
            .WithColumn("schedule_id").AsGuid().NotNullable()
            .WithColumn("weekday").AsInt16().NotNullable()
            .WithColumn("start_time").AsTime().NotNullable()
            .WithColumn("end_time").AsTime().NotNullable();

        Create.Index("IX_work_schedule_days_schedule_weekday")
            .OnTable("work_schedule_days")
            .OnColumn("schedule_id").Ascending()
            .OnColumn("weekday").Ascending()
            .WithOptions().Unique();

        Execute.Sql("""
            ALTER TABLE employees
            ADD CONSTRAINT CHK_employees_employment_type
            CHECK (employment_type IN ('FullTime', 'PartTime'));
            """);

        Execute.Sql("""
            ALTER TABLE work_schedules
            ADD CONSTRAINT CHK_work_schedules_period
            CHECK (effective_to IS NULL OR effective_to > effective_from);
            """);

        Execute.Sql("""
            ALTER TABLE work_schedule_days
            ADD CONSTRAINT CHK_work_schedule_days_weekday
            CHECK (weekday BETWEEN 1 AND 5);
            """);

        Execute.Sql("""
            ALTER TABLE work_schedule_days
            ADD CONSTRAINT CHK_work_schedule_days_times
            CHECK (end_time > start_time);
            """);

        Execute.Sql("CREATE EXTENSION IF NOT EXISTS btree_gist;");

        Execute.Sql("""
            ALTER TABLE work_schedules
            ADD CONSTRAINT UX_work_schedules_no_overlap
            EXCLUDE USING gist (
                employee_id WITH =,
                daterange(effective_from, COALESCE(effective_to, DATE 'infinity'), '[)') WITH &&
            );
            """);

        Execute.Sql("""
            ALTER TABLE employees
            ADD CONSTRAINT FK_employees_department
            FOREIGN KEY (department_id) REFERENCES departments(id);
            """);

        Execute.Sql("""
            ALTER TABLE work_schedules
            ADD CONSTRAINT FK_work_schedules_employee
            FOREIGN KEY (employee_id) REFERENCES employees(id);
            """);

        Execute.Sql("""
            ALTER TABLE work_schedules
            ADD CONSTRAINT FK_work_schedules_created_by
            FOREIGN KEY (created_by) REFERENCES users(id);
            """);

        Execute.Sql("""
            ALTER TABLE work_schedule_days
            ADD CONSTRAINT FK_work_schedule_days_schedule
            FOREIGN KEY (schedule_id) REFERENCES work_schedules(id) ON DELETE CASCADE;
            """);

        Execute.Sql("""
            ALTER TABLE users
            ADD CONSTRAINT FK_users_employee
            FOREIGN KEY (employee_id) REFERENCES employees(id);
            """);
    }

    public override void Down()
    {
        Execute.Sql("ALTER TABLE users DROP CONSTRAINT IF EXISTS FK_users_employee;");
        Delete.Table("work_schedule_days");
        Delete.Table("work_schedules");
        Delete.Table("employees");
        Delete.Table("departments");
    }
}
