using LinqToDB.Mapping;

namespace BoHolidayCalcRepo.repo.Entities;

[Table("work_schedules")]
public sealed class WorkScheduleEntity
{
    [PrimaryKey, Column("id")]
    public Guid Id { get; set; }

    [Column("employee_id"), NotNull]
    public Guid EmployeeId { get; set; }

    [Column("effective_from"), NotNull]
    public DateOnly EffectiveFrom { get; set; }

    [Column("effective_to")]
    public DateOnly? EffectiveTo { get; set; }

    [Column("label"), NotNull]
    public string Label { get; set; } = "Standard";

    [Column("created_by")]
    public Guid? CreatedBy { get; set; }
}

[Table("work_schedule_days")]
public sealed class WorkScheduleDayEntity
{
    [PrimaryKey, Column("id")]
    public Guid Id { get; set; }

    [Column("schedule_id"), NotNull]
    public Guid ScheduleId { get; set; }

    [Column("weekday"), NotNull]
    public short Weekday { get; set; }

    [Column("start_time"), NotNull]
    public TimeSpan StartTime { get; set; }

    [Column("end_time"), NotNull]
    public TimeSpan EndTime { get; set; }
}
