using LinqToDB.Mapping;

namespace BoHolidayCalcRepo.repo.Entities;

[Table("departments")]
public sealed class DepartmentEntity
{
    [PrimaryKey, Column("id")]
    public Guid Id { get; set; }

    [Column("name"), NotNull]
    public string Name { get; set; } = string.Empty;

    [Column("is_active"), NotNull]
    public bool IsActive { get; set; } = true;
}
