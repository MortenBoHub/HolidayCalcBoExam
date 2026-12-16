using LinqToDB.Mapping;

namespace BoHolidayCalcRepo.repo.Entities;

[Table("holiday_lots")]
public sealed class HolidayLotEntity
{
    [PrimaryKey, Column("id")]
    public Guid Id { get; set; }

    [Column("employee_id"), NotNull]
    public Guid EmployeeId { get; set; }

    [Column("account"), NotNull]
    public string Account { get; set; } = RequestAccounts.Weeks1To5;

    [Column("initial_hours"), NotNull]
    public decimal InitialHours { get; set; }

    [Column("remaining_hours"), NotNull]
    public decimal RemainingHours { get; set; }

    [Column("earned_month"), NotNull]
    public DateOnly EarnedMonth { get; set; }

    [Column("usage_start"), NotNull]
    public DateOnly UsageStart { get; set; }

    [Column("expiry_date"), NotNull]
    public DateOnly ExpiryDate { get; set; }

    [Column("version"), NotNull]
    public int Version { get; set; }
}

[Table("holiday_requests")]
public sealed class HolidayRequestEntity
{
    [PrimaryKey, Column("id")]
    public Guid Id { get; set; }

    [Column("employee_id"), NotNull]
    public Guid EmployeeId { get; set; }

    [Column("account"), NotNull]
    public string Account { get; set; } = RequestAccounts.Weeks1To5;

    [Column("start_date"), NotNull]
    public DateOnly StartDate { get; set; }

    [Column("end_date"), NotNull]
    public DateOnly EndDate { get; set; }

    [Column("cost_hours"), NotNull]
    public decimal CostHours { get; set; }

    [Column("status"), NotNull]
    public string Status { get; set; } = RequestStatuses.Pending;

    [Column("submitted_by"), NotNull]
    public Guid SubmittedBy { get; set; }

    [Column("decided_by")]
    public Guid? DecidedBy { get; set; }

    [Column("decision_note")]
    public string? DecisionNote { get; set; }

    [Column("is_self_approval"), NotNull]
    public bool IsSelfApproval { get; set; }

    [Column("rule_set_version"), NotNull]
    public string RuleSetVersion { get; set; } = "v1";

    [Column("created_at"), NotNull]
    public DateTimeOffset CreatedAt { get; set; }

    [Column("decided_at")]
    public DateTimeOffset? DecidedAt { get; set; }

    [Column("cancellation_requested_at")]
    public DateTimeOffset? CancellationRequestedAt { get; set; }

    [Column("cancellation_reason")]
    public string? CancellationReason { get; set; }

    [Column("cancellation_decided_at")]
    public DateTimeOffset? CancellationDecidedAt { get; set; }

    [Column("cancellation_decided_by")]
    public Guid? CancellationDecidedBy { get; set; }

    [Column("cancellation_decision_note")]
    public string? CancellationDecisionNote { get; set; }

    [Column("cancellation_is_self_approval"), NotNull]
    public bool CancellationIsSelfApproval { get; set; }

    [Column("cancelled_at")]
    public DateTimeOffset? CancelledAt { get; set; }

    [Column("version"), NotNull]
    public int Version { get; set; }
}

[Table("ledger_entries")]
public sealed class LedgerEntryEntity
{
    [PrimaryKey, Column("id")]
    public Guid Id { get; set; }

    [Column("employee_id"), NotNull]
    public Guid EmployeeId { get; set; }

    [Column("request_id")]
    public Guid? RequestId { get; set; }

    [Column("lot_id")]
    public Guid? LotId { get; set; }

    [Column("account"), NotNull]
    public string Account { get; set; } = RequestAccounts.Weeks1To5;

    [Column("entry_type"), NotNull]
    public string EntryType { get; set; } = LedgerEntryTypes.Reservation;

    [Column("hours"), NotNull]
    public decimal Hours { get; set; }

    [Column("occurred_on"), NotNull]
    public DateOnly OccurredOn { get; set; }

    [Column("created_by")]
    public Guid? CreatedBy { get; set; }

    [Column("note")]
    public string? Note { get; set; }

    [Column("rule_set_version"), NotNull]
    public string RuleSetVersion { get; set; } = "v1";

    [Column("created_at"), NotNull]
    public DateTimeOffset CreatedAt { get; set; }

    [Column("version"), NotNull]
    public int Version { get; set; }
}

[Table("calendar_days")]
public sealed class CalendarDayEntity
{
    [PrimaryKey, Column("date")]
    public DateOnly Date { get; set; }

    [Column("type"), NotNull]
    public string Type { get; set; } = CalendarDayTypes.Working;

    [Column("label")]
    public string? Label { get; set; }
}

public static class RequestAccounts
{
    public const string Weeks1To5 = "Weeks1To5";
    public const string Week6 = "Week6";
}

public static class RequestStatuses
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
    public const string CancellationPending = "CancellationPending";
    public const string Cancelled = "Cancelled";

    /// <summary>Statuses that still block the booked holiday dates.</summary>
    public static bool IsActiveBooking(string status) =>
        status is Approved or CancellationPending;
}

public static class LedgerEntryTypes
{
    public const string Accrual = "Accrual";
    public const string Reservation = "Reservation";
    public const string ReservationRelease = "ReservationRelease";
    public const string Usage = "Usage";
    public const string Cancellation = "Cancellation";
    public const string TransferOut = "TransferOut";
    public const string TransferIn = "TransferIn";
    public const string ScheduleChangeAdjustment = "ScheduleChangeAdjustment";
    public const string Expiry = "Expiry";
    public const string Adjustment = "Adjustment";
}

public static class CalendarDayTypes
{
    public const string Working = "Working";
    public const string PublicHoliday = "PublicHoliday";
    public const string CompanyDayOff = "CompanyDayOff";
}

public sealed record LotUpdate(Guid LotId, int ExpectedVersion, decimal NewRemainingHours);

[Table("transfer_requests")]
public sealed class TransferRequestEntity
{
    [PrimaryKey, Column("id")]
    public Guid Id { get; set; }

    [Column("employee_id"), NotNull]
    public Guid EmployeeId { get; set; }

    [Column("account"), NotNull]
    public string Account { get; set; } = RequestAccounts.Weeks1To5;

    [Column("hours"), NotNull]
    public decimal Hours { get; set; }

    [Column("status"), NotNull]
    public string Status { get; set; } = RequestStatuses.Pending;

    [Column("written_agreement"), NotNull]
    public bool WrittenAgreement { get; set; }

    [Column("note")]
    public string? Note { get; set; }

    [Column("submitted_by"), NotNull]
    public Guid SubmittedBy { get; set; }

    [Column("submitted_at"), NotNull]
    public DateTimeOffset SubmittedAt { get; set; }

    [Column("decided_by")]
    public Guid? DecidedBy { get; set; }

    [Column("decided_at")]
    public DateTimeOffset? DecidedAt { get; set; }

    [Column("decision_note")]
    public string? DecisionNote { get; set; }

    [Column("is_self_approval"), NotNull]
    public bool IsSelfApproval { get; set; }

    [Column("deadline_date"), NotNull]
    public DateOnly DeadlineDate { get; set; }

    [Column("target_usage_start"), NotNull]
    public DateOnly TargetUsageStart { get; set; }

    [Column("target_expiry_date"), NotNull]
    public DateOnly TargetExpiryDate { get; set; }

    [Column("version"), NotNull]
    public int Version { get; set; }
}
