using BoHolidayCalcService.service.Engine;

namespace BoHolidayCalcService.service.Requests;

public sealed record PreviewRequestDto(HolidayAccount Account, DateOnly From, DateOnly To);

public sealed record RequestPreviewDto(
    decimal CostHours,
    int WorkingDays,
    IReadOnlyList<DateOnly> WorkingDates,
    decimal BalanceBefore,
    decimal BalanceAfter,
    decimal ProjectedAtAug31,
    IReadOnlyList<string> Violations);

public sealed record SubmitRequestDto(
    HolidayAccount Account,
    DateOnly From,
    DateOnly To,
    string? Note);

public sealed record HolidayRequestDto(
    Guid Id,
    Guid EmployeeId,
    HolidayAccount Account,
    DateOnly From,
    DateOnly To,
    decimal CostHours,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? DecidedAt,
    string? DecisionNote,
    bool IsSelfApproval,
    DateTimeOffset? CancellationRequestedAt,
    string? CancellationReason,
    DateTimeOffset? CancellationDecidedAt,
    string? CancellationDecisionNote,
    DateTimeOffset? CancelledAt);

public sealed record DecideRequestDto(string? Note);

public sealed record CancelRequestDto(string Reason);

public sealed record DecideCancellationDto(string? Note);

public sealed record LotDto(
    Guid Id,
    HolidayAccount Account,
    DateOnly EarnedMonth,
    DateOnly UsageStart,
    DateOnly ExpiryDate,
    decimal InitialHours,
    decimal RemainingHours);

public sealed record BalanceDto(
    decimal Hours,
    decimal DayEquivalent,
    IReadOnlyList<LotDto> Lots);

public sealed record LedgerEntryDto(
    Guid Id,
    Guid? RequestId,
    Guid? LotId,
    HolidayAccount Account,
    string EntryType,
    decimal Hours,
    DateOnly OccurredOn,
    DateTimeOffset CreatedAt,
    string? Note);

public sealed record ProjectionAccountDto(
    HolidayAccount Account,
    DateOnly AsOfDate,
    decimal CurrentHours,
    decimal ProjectedHours,
    decimal DayEquivalent,
    int MaxConsecutiveWorkingDays);

public sealed record ProjectionDto(
    DateOnly AsOfDate,
    IReadOnlyList<ProjectionAccountDto> Accounts);

public sealed record SubmitTransferDto(HolidayAccount Account, decimal Hours, bool WrittenAgreement, string? Note);

public sealed record TransferRequestDto(
    Guid Id,
    Guid EmployeeId,
    HolidayAccount Account,
    decimal Hours,
    string Status,
    bool WrittenAgreement,
    string? Note,
    DateTimeOffset SubmittedAt,
    DateTimeOffset? DecidedAt,
    string? DecisionNote,
    bool IsSelfApproval,
    DateOnly DeadlineDate,
    DateOnly TargetUsageStart,
    DateOnly TargetExpiryDate);

public sealed record DecideTransferDto(string? Note);

public sealed record ScheduleConversionDto(
    Guid EmployeeId,
    DateOnly EffectiveFrom,
    decimal OldHoursPerDay,
    decimal NewHoursPerDay,
    int LotsConverted,
    int RequestsRecosted);

public sealed record ExpiryRunResultDto(DateOnly AsOfDate, int ExpiredLots);
