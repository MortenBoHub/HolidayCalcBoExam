using BoHolidayCalcRepo.repo.Entities;

namespace BoHolidayCalcRepo.repo.Repositories;

public interface IHolidayLedgerRepository
{
    Task<List<HolidayRequestEntity>> GetByEmployeeAsync(Guid employeeId, CancellationToken ct = default);
    Task<List<HolidayRequestEntity>> GetRequestsInRangeAsync(DateOnly from, DateOnly to, CancellationToken ct = default);
    Task<HolidayRequestEntity?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<List<LedgerEntryEntity>> GetLedgerByEmployeeAsync(Guid employeeId, CancellationToken ct = default);
    Task<List<LedgerEntryEntity>> GetLedgerByRequestAsync(Guid requestId, CancellationToken ct = default);
    Task<List<HolidayLotEntity>> GetLotsByEmployeeAsync(Guid employeeId, CancellationToken ct = default);
    Task<HolidayLotEntity?> GetLotByKeyAsync(Guid employeeId, string account, DateOnly earnedMonth, CancellationToken ct = default);
    Task InsertLotAsync(HolidayLotEntity lot, CancellationToken ct = default);
    Task InsertLedgerEntryAsync(LedgerEntryEntity entry, CancellationToken ct = default);
    Task<List<CalendarDayEntity>> GetCalendarDaysAsync(DateOnly from, DateOnly to, CancellationToken ct = default);
    Task<List<CalendarDayEntity>> GetAllCalendarDaysAsync(CancellationToken ct = default);
    Task<CalendarDayEntity?> GetCalendarDayAsync(DateOnly date, CancellationToken ct = default);
    Task UpsertCalendarDayAsync(CalendarDayEntity entity, CancellationToken ct = default);
    Task<bool> DeleteCalendarDayAsync(DateOnly date, CancellationToken ct = default);
    Task<int> ExpireDueLotsAsync(DateOnly asOfDate, Guid? employeeId, Guid? actorUserId, CancellationToken ct = default);
    Task<bool> HasOverlapAsync(Guid employeeId, DateOnly from, DateOnly to, Guid? excludeRequestId, CancellationToken ct = default);
    Task SubmitAsync(
        HolidayRequestEntity request,
        IReadOnlyList<LedgerEntryEntity> entries,
        IReadOnlyList<LotUpdate> updates,
        CancellationToken ct = default);
    Task<bool> ApproveAsync(
        Guid requestId,
        int expectedVersion,
        Guid decidedBy,
        bool isSelfApproval,
        string? note,
        IReadOnlyList<LedgerEntryEntity> entries,
        IReadOnlyList<LotUpdate> updates,
        CancellationToken ct = default);
    Task<bool> RejectAsync(
        Guid requestId,
        int expectedVersion,
        Guid decidedBy,
        bool isSelfApproval,
        string? note,
        IReadOnlyList<LedgerEntryEntity> entries,
        IReadOnlyList<LotUpdate> updates,
        CancellationToken ct = default);
    Task<bool> SubmitCancellationAsync(
        Guid requestId,
        int expectedVersion,
        string reason,
        DateTimeOffset requestedAt,
        CancellationToken ct = default);
    Task<bool> DecideCancellationAsync(
        Guid requestId,
        int expectedVersion,
        string newStatus,
        Guid decidedBy,
        bool isSelfApproval,
        string? note,
        DateTimeOffset decidedAt,
        DateTimeOffset? cancelledAt,
        IReadOnlyList<LedgerEntryEntity> entries,
        IReadOnlyList<LotUpdate> updates,
        CancellationToken ct = default);

    Task<List<TransferRequestEntity>> GetTransfersByEmployeeAsync(Guid employeeId, CancellationToken ct = default);
    Task<List<TransferRequestEntity>> GetPendingTransfersAsync(CancellationToken ct = default);
    Task<TransferRequestEntity?> GetTransferByIdAsync(Guid id, CancellationToken ct = default);
    Task InsertTransferAsync(TransferRequestEntity entity, CancellationToken ct = default);
    Task<bool> DecideTransferAsync(
        Guid transferId,
        int expectedVersion,
        string newStatus,
        Guid decidedBy,
        bool isSelfApproval,
        string? note,
        DateTimeOffset decidedAt,
        IReadOnlyList<LedgerEntryEntity> entries,
        IReadOnlyList<LotUpdate> updates,
        CancellationToken ct = default);

    Task ApplyScheduleConversionAsync(ScheduleConversionBatch batch, CancellationToken ct = default);
    Task ApplyLotAdjustmentAsync(Guid lotId, int expectedVersion, decimal newRemainingHours, LedgerEntryEntity entry, CancellationToken ct = default);
}
