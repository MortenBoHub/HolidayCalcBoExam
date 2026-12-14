using LinqToDB.Mapping;

namespace BoHolidayCalcRepo.repo.Entities;

[Table("employees")]
public sealed class EmployeeEntity
{
    [PrimaryKey, Column("id")]
    public Guid Id { get; set; }

    [Column("first_name"), NotNull]
    public string FirstName { get; set; } = string.Empty;

    [Column("last_name"), NotNull]
    public string LastName { get; set; } = string.Empty;

    [Column("org_email"), NotNull]
    public string OrgEmail { get; set; } = string.Empty;

    [Column("department_id"), NotNull]
    public Guid DepartmentId { get; set; }

    [Column("employment_type"), NotNull]
    public string EmploymentType { get; set; } = EmploymentTypes.FullTime;

    [Column("employment_start"), NotNull]
    public DateOnly EmploymentStart { get; set; }

    [Column("employment_end")]
    public DateOnly? EmploymentEnd { get; set; }

    [Column("is_active"), NotNull]
    public bool IsActive { get; set; } = true;
}

public static class EmploymentTypes
{
    public const string FullTime = "FullTime";
    public const string PartTime = "PartTime";
}
