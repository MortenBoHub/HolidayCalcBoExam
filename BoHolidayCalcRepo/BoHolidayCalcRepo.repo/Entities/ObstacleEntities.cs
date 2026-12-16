using LinqToDB.Mapping;

namespace BoHolidayCalcRepo.repo.Entities;

[Table("obstacles")]
public sealed class ObstacleEntity
{
    [PrimaryKey, Column("id")] public Guid Id { get; set; }
    [Column("employee_id"), NotNull] public Guid EmployeeId { get; set; }
    [Column("request_id")] public Guid? RequestId { get; set; }
    [Column("type"), NotNull] public string Type { get; set; } = string.Empty;
    [Column("start_date"), NotNull] public DateOnly StartDate { get; set; }
    [Column("end_date"), NotNull] public DateOnly EndDate { get; set; }
    [Column("documented"), NotNull] public bool Documented { get; set; }
    [Column("cost_bearer"), NotNull] public string CostBearer { get; set; } = string.Empty;
    [Column("replacement_hours"), NotNull] public decimal ReplacementHours { get; set; }
    [Column("returned_hours"), NotNull] public decimal ReturnedHours { get; set; }
    [Column("status"), NotNull] public string Status { get; set; } = ObstacleStatuses.Open;
    [Column("note")] public string? Note { get; set; }
    [Column("created_by")] public Guid? CreatedBy { get; set; }
    [Column("created_at"), NotNull] public DateTimeOffset CreatedAt { get; set; }
    [Column("updated_by")] public Guid? UpdatedBy { get; set; }
    [Column("updated_at")] public DateTimeOffset? UpdatedAt { get; set; }
}

[Table("obstacle_audit")]
public sealed class ObstacleAuditEntity
{
    [PrimaryKey, Column("id")] public Guid Id { get; set; }
    [Column("obstacle_id"), NotNull] public Guid ObstacleId { get; set; }
    [Column("action"), NotNull] public string Action { get; set; } = string.Empty;
    [Column("actor_user_id")] public Guid? ActorUserId { get; set; }
    [Column("details")] public string? Details { get; set; }
    [Column("created_at"), NotNull] public DateTimeOffset CreatedAt { get; set; }
}

public static class ObstacleStatuses
{
    public const string Open = "Open";
    public const string Resolved = "Resolved";
}

public static class ObstacleTypes
{
    public static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        "Illness", "ParentalLeave", "Other"
    };
}
