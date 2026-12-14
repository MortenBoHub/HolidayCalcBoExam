using LinqToDB;
using LinqToDB.Mapping;

namespace BoHolidayCalcRepo.repo.Entities;

[Table("users")]
public sealed class UserEntity
{
    [PrimaryKey, Column("id")]
    public Guid Id { get; set; }

    [Column("email"), NotNull]
    public string Email { get; set; } = string.Empty;

    [Column("password_hash"), NotNull]
    public string PasswordHash { get; set; } = string.Empty;

    [Column("display_name"), NotNull]
    public string DisplayName { get; set; } = string.Empty;

    [Column("role"), NotNull]
    public string Role { get; set; } = UserRoles.Employee;

    [Column("employee_id")]
    public Guid? EmployeeId { get; set; }

    [Column("is_active"), NotNull]
    public bool IsActive { get; set; } = true;
}

public static class UserRoles
{
    public const string Employee = "Employee";
    public const string Accountant = "Accountant";
    public const string SystemOwner = "SystemOwner";
}
