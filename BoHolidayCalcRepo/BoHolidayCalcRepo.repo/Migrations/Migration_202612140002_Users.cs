using FluentMigrator;

namespace BoHolidayCalcRepo.repo.Migrations;

[Migration(202612140002)]
public sealed class Migration_202612140002_Users : Migration
{
    public override void Up()
    {
        Create.Table("users")
            .WithColumn("id").AsGuid().PrimaryKey()
            .WithColumn("email").AsString(320).NotNullable().Unique()
            .WithColumn("password_hash").AsString(512).NotNullable()
            .WithColumn("display_name").AsString(200).NotNullable()
            .WithColumn("role").AsString(50).NotNullable()
            .WithColumn("employee_id").AsGuid().Nullable()
            .WithColumn("is_active").AsBoolean().NotNullable().WithDefaultValue(true);

        Execute.Sql("""
            CREATE UNIQUE INDEX "UX_users_active_accountant"
            ON users (role)
            WHERE role = 'Accountant' AND is_active = true;
            """);
        Execute.Sql("""
            CREATE UNIQUE INDEX "UX_users_active_systemowner"
            ON users (role)
            WHERE role = 'SystemOwner' AND is_active = true;
            """);
    }

    public override void Down()
    {
        Delete.Table("users");
    }
}
