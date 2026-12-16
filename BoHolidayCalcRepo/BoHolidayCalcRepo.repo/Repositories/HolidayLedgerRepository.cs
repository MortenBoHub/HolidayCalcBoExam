using BoHolidayCalcRepo.repo.Entities;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;

namespace BoHolidayCalcRepo.repo.Repositories;

public sealed class HolidayLedgerRepository : IHolidayLedgerRepository
{
    private readonly string _connectionString;

    public HolidayLedgerRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<List<HolidayRequestEntity>> GetByEmployeeAsync(Guid employeeId, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<HolidayRequestEntity>()
            .Where(r => r.EmployeeId == employeeId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<List<HolidayRequestEntity>> GetRequestsInRangeAsync(
        DateOnly from,
        DateOnly to,
        CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<HolidayRequestEntity>()
            .Where(r => r.StartDate <= to && r.EndDate >= from)
            .OrderBy(r => r.StartDate)
            .ThenBy(r => r.EmployeeId)
            .ToListAsync(ct);
    }

    public async Task<HolidayRequestEntity?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<HolidayRequestEntity>().FirstOrDefaultAsync(r => r.Id == id, ct);
    }

    public async Task<List<LedgerEntryEntity>> GetLedgerByEmployeeAsync(Guid employeeId, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<LedgerEntryEntity>()
            .Where(e => e.EmployeeId == employeeId)
            .OrderBy(e => e.OccurredOn)
            .ThenBy(e => e.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<List<LedgerEntryEntity>> GetLedgerByRequestAsync(Guid requestId, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<LedgerEntryEntity>()
            .Where(e => e.RequestId == requestId)
            .OrderBy(e => e.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<List<HolidayLotEntity>> GetLotsByEmployeeAsync(Guid employeeId, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<HolidayLotEntity>()
            .Where(l => l.EmployeeId == employeeId)
            .OrderBy(l => l.EarnedMonth)
            .ThenBy(l => l.Account)
            .ToListAsync(ct);
    }

    public async Task<HolidayLotEntity?> GetLotByKeyAsync(
        Guid employeeId,
        string account,
        DateOnly earnedMonth,
        CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<HolidayLotEntity>().FirstOrDefaultAsync(
            l => l.EmployeeId == employeeId && l.Account == account && l.EarnedMonth == earnedMonth,
            ct);
    }

    public async Task InsertLotAsync(HolidayLotEntity lot, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await db.InsertAsync(lot, token: ct);
    }

    public async Task InsertLedgerEntryAsync(LedgerEntryEntity entry, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await db.InsertAsync(entry, token: ct);
    }

    public async Task<List<CalendarDayEntity>> GetCalendarDaysAsync(DateOnly from, DateOnly to, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<CalendarDayEntity>()
            .Where(d => d.Date >= from && d.Date <= to)
            .OrderBy(d => d.Date)
            .ToListAsync(ct);
    }

    public async Task<List<CalendarDayEntity>> GetAllCalendarDaysAsync(CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<CalendarDayEntity>()
            .OrderBy(d => d.Date)
            .ToListAsync(ct);
    }

    public async Task<CalendarDayEntity?> GetCalendarDayAsync(DateOnly date, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<CalendarDayEntity>().FirstOrDefaultAsync(d => d.Date == date, ct);
    }

    public async Task UpsertCalendarDayAsync(CalendarDayEntity entity, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        var affected = await db.ExecuteAsync(
            """
            UPDATE calendar_days
            SET type = @type, label = @label
            WHERE date = @date
            """,
            new { date = entity.Date, type = entity.Type, label = entity.Label },
            ct);

        if (affected == 0)
        {
            await db.InsertAsync(entity, token: ct);
        }
    }

    public async Task<bool> DeleteCalendarDayAsync(DateOnly date, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        var affected = await db.ExecuteAsync("DELETE FROM calendar_days WHERE date = @date", new { date }, ct);
        return affected > 0;
    }

    public async Task<int> ExpireDueLotsAsync(DateOnly asOfDate, Guid? employeeId, Guid? actorUserId, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await using var transaction = await db.BeginTransactionAsync(ct);

        try
        {
            var query = db.GetTable<HolidayLotEntity>()
                .Where(l => l.ExpiryDate <= asOfDate && l.RemainingHours > 0);

            if (employeeId.HasValue)
            {
                var id = employeeId.Value;
                query = query.Where(l => l.EmployeeId == id);
            }

            var dueLots = await query
                .OrderBy(l => l.EmployeeId)
                .ThenBy(l => l.ExpiryDate)
                .ToListAsync(ct);

            var expiredCount = 0;
            var now = DateTimeOffset.UtcNow;
            foreach (var lot in dueLots)
            {
                var updated = await db.ExecuteAsync(
                    """
                    UPDATE holiday_lots
                    SET remaining_hours = 0, version = version + 1
                    WHERE id = @id AND version = @version AND remaining_hours > 0
                    """,
                    new { id = lot.Id, version = lot.Version },
                    ct);

                if (updated != 1)
                {
                    continue;
                }

                await db.InsertAsync(new LedgerEntryEntity
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = lot.EmployeeId,
                    RequestId = null,
                    LotId = lot.Id,
                    Account = lot.Account,
                    EntryType = LedgerEntryTypes.Expiry,
                    Hours = -lot.RemainingHours,
                    OccurredOn = lot.ExpiryDate,
                    CreatedBy = actorUserId,
                    Note = "Lot expired automatically (no payout).",
                    RuleSetVersion = "v1",
                    CreatedAt = now,
                    Version = 0
                }, token: ct);

                expiredCount++;
            }

            await transaction.CommitAsync(ct);
            return expiredCount;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<bool> HasOverlapAsync(
        Guid employeeId,
        DateOnly from,
        DateOnly to,
        Guid? excludeRequestId,
        CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<HolidayRequestEntity>()
            .AnyAsync(
                r => r.EmployeeId == employeeId
                     && (r.Status == RequestStatuses.Pending
                         || r.Status == RequestStatuses.Approved
                         || r.Status == RequestStatuses.CancellationPending)
                     && (excludeRequestId == null || r.Id != excludeRequestId.Value)
                     && r.StartDate <= to
                     && r.EndDate >= from,
                ct);
    }

    public async Task SubmitAsync(
        HolidayRequestEntity request,
        IReadOnlyList<LedgerEntryEntity> entries,
        IReadOnlyList<LotUpdate> updates,
        CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await using var transaction = await db.BeginTransactionAsync(ct);

        try
        {
            await db.InsertAsync(request, token: ct);

            foreach (var entry in entries)
            {
                await db.InsertAsync(entry, token: ct);
            }

            foreach (var update in updates)
            {
                var affected = await db.ExecuteAsync(
                    """
                    UPDATE holiday_lots
                    SET remaining_hours = @remaining, version = version + 1
                    WHERE id = @id AND version = @expectedVersion
                    """,
                    new { remaining = update.NewRemainingHours, id = update.LotId, expectedVersion = update.ExpectedVersion },
                    ct);

                if (affected != 1)
                {
                    throw new InvalidOperationException($"Lot {update.LotId} changed while submitting the request.");
                }
            }

            await transaction.CommitAsync(ct);
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<bool> ApproveAsync(
        Guid requestId,
        int expectedVersion,
        Guid decidedBy,
        bool isSelfApproval,
        string? note,
        IReadOnlyList<LedgerEntryEntity> entries,
        IReadOnlyList<LotUpdate> updates,
        CancellationToken ct = default)
    {
        return await DecideAsync(
            requestId,
            expectedVersion,
            RequestStatuses.Approved,
            decidedBy,
            isSelfApproval,
            note,
            entries,
            updates,
            ct);
    }

    public async Task<bool> RejectAsync(
        Guid requestId,
        int expectedVersion,
        Guid decidedBy,
        bool isSelfApproval,
        string? note,
        IReadOnlyList<LedgerEntryEntity> entries,
        IReadOnlyList<LotUpdate> updates,
        CancellationToken ct = default)
    {
        return await DecideAsync(
            requestId,
            expectedVersion,
            RequestStatuses.Rejected,
            decidedBy,
            isSelfApproval,
            note,
            entries,
            updates,
            ct);
    }

    private async Task<bool> DecideAsync(
        Guid requestId,
        int expectedVersion,
        string newStatus,
        Guid decidedBy,
        bool isSelfApproval,
        string? note,
        IReadOnlyList<LedgerEntryEntity> entries,
        IReadOnlyList<LotUpdate> updates,
        CancellationToken ct)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await using var transaction = await db.BeginTransactionAsync(ct);

        try
        {
            var affected = await db.ExecuteAsync(
                """
                UPDATE holiday_requests
                SET status = @status,
                    decided_by = @decidedBy,
                    decided_at = @decidedAt,
                    decision_note = @note,
                    is_self_approval = @isSelfApproval,
                    version = version + 1
                WHERE id = @id AND version = @expectedVersion AND status = 'Pending'
                """,
                new
                {
                    status = newStatus,
                    decidedBy,
                    decidedAt = DateTimeOffset.UtcNow,
                    note,
                    isSelfApproval,
                    id = requestId,
                    expectedVersion
                },
                ct);

            if (affected != 1)
            {
                await transaction.RollbackAsync(ct);
                return false;
            }

            foreach (var update in updates)
            {
                var lotAffected = await db.ExecuteAsync(
                    """
                    UPDATE holiday_lots
                    SET remaining_hours = @remaining, version = version + 1
                    WHERE id = @id AND version = @expectedVersion
                    """,
                    new { remaining = update.NewRemainingHours, id = update.LotId, expectedVersion = update.ExpectedVersion },
                    ct);

                if (lotAffected != 1)
                {
                    throw new InvalidOperationException($"Lot {update.LotId} changed while deciding the request.");
                }
            }

            foreach (var entry in entries)
            {
                await db.InsertAsync(entry, token: ct);
            }

            await transaction.CommitAsync(ct);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<bool> SubmitCancellationAsync(
        Guid requestId,
        int expectedVersion,
        string reason,
        DateTimeOffset requestedAt,
        CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.ExecuteAsync(
            """
            UPDATE holiday_requests
            SET status = @status,
                cancellation_requested_at = @requestedAt,
                cancellation_reason = @reason,
                version = version + 1
            WHERE id = @id AND version = @expectedVersion AND status = 'Approved'
            """,
            new
            {
                status = RequestStatuses.CancellationPending,
                requestedAt,
                reason,
                id = requestId,
                expectedVersion
            },
            ct) == 1;
    }

    public async Task<bool> DecideCancellationAsync(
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
        CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await using var transaction = await db.BeginTransactionAsync(ct);

        try
        {
            var affected = await db.ExecuteAsync(
                """
                UPDATE holiday_requests
                SET status = @status,
                    cancellation_decided_at = @decidedAt,
                    cancellation_decided_by = @decidedBy,
                    cancellation_decision_note = @note,
                    cancellation_is_self_approval = @isSelfApproval,
                    cancelled_at = @cancelledAt,
                    version = version + 1
                WHERE id = @id AND version = @expectedVersion AND status = 'CancellationPending'
                """,
                new
                {
                    status = newStatus,
                    decidedAt,
                    decidedBy,
                    note,
                    isSelfApproval,
                    cancelledAt,
                    id = requestId,
                    expectedVersion
                },
                ct);

            if (affected != 1)
            {
                await transaction.RollbackAsync(ct);
                return false;
            }

            foreach (var update in updates)
            {
                var lotAffected = await db.ExecuteAsync(
                    """
                    UPDATE holiday_lots
                    SET remaining_hours = @remaining, version = version + 1
                    WHERE id = @id AND version = @expectedVersion
                    """,
                    new { remaining = update.NewRemainingHours, id = update.LotId, expectedVersion = update.ExpectedVersion },
                    ct);

                if (lotAffected != 1)
                {
                    throw new InvalidOperationException($"Lot {update.LotId} changed while deciding the cancellation.");
                }
            }

            foreach (var entry in entries)
            {
                await db.InsertAsync(entry, token: ct);
            }

            await transaction.CommitAsync(ct);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<List<TransferRequestEntity>> GetTransfersByEmployeeAsync(Guid employeeId, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<TransferRequestEntity>()
            .Where(t => t.EmployeeId == employeeId)
            .OrderByDescending(t => t.SubmittedAt)
            .ToListAsync(ct);
    }

    public async Task<List<TransferRequestEntity>> GetPendingTransfersAsync(CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<TransferRequestEntity>()
            .Where(t => t.Status == RequestStatuses.Pending)
            .OrderBy(t => t.SubmittedAt)
            .ToListAsync(ct);
    }

    public async Task<TransferRequestEntity?> GetTransferByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<TransferRequestEntity>().FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    public async Task InsertTransferAsync(TransferRequestEntity entity, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await db.InsertAsync(entity, token: ct);
    }

    public async Task ApplyLotAdjustmentAsync(Guid lotId, int expectedVersion, decimal newRemainingHours, LedgerEntryEntity entry, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await using var transaction = await db.BeginTransactionAsync(ct);
        try
        {
            var affected = await db.ExecuteAsync(
                "UPDATE holiday_lots SET remaining_hours = @remaining, version = version + 1 WHERE id = @id AND version = @expectedVersion",
                new { remaining = newRemainingHours, id = lotId, expectedVersion },
                ct);
            if (affected != 1)
                throw new InvalidOperationException($"Lot {lotId} changed while applying adjustment.");

            await db.InsertAsync(entry, token: ct);
            await transaction.CommitAsync(ct);
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }
    public async Task ApplyScheduleConversionAsync(
        ScheduleConversionBatch batch,
        CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await using var transaction = await db.BeginTransactionAsync(ct);

        try
        {
            foreach (var update in batch.LotUpdates)
            {
                var affected = await db.ExecuteAsync(
                    """
                    UPDATE holiday_lots
                    SET remaining_hours = @remaining, version = version + 1
                    WHERE id = @id AND version = @expectedVersion
                    """,
                    new { remaining = update.NewRemainingHours, id = update.LotId, expectedVersion = update.ExpectedVersion },
                    ct);

                if (affected != 1)
                {
                    var current = await db.GetTable<HolidayLotEntity>().FirstOrDefaultAsync(l => l.Id == update.LotId, ct);
                    if (current is null || current.RemainingHours != update.NewRemainingHours)
                    {
                        throw new InvalidOperationException($"Lot {update.LotId} changed while converting the schedule.");
                    }
                }
            }

            foreach (var update in batch.RequestUpdates)
            {
                var affected = await db.ExecuteAsync(
                    """
                    UPDATE holiday_requests
                    SET cost_hours = @costHours, version = version + 1
                    WHERE id = @id AND version = @expectedVersion
                    """,
                    new { costHours = update.NewCostHours, id = update.RequestId, expectedVersion = update.ExpectedVersion },
                    ct);

                if (affected != 1)
                {
                    throw new InvalidOperationException($"Holiday request {update.RequestId} changed while converting the schedule.");
                }
            }

            foreach (var entry in batch.LedgerEntries)
            {
                await db.InsertAsync(entry, token: ct);
            }

            await transaction.CommitAsync(ct);
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<bool> DecideTransferAsync(
        Guid transferId,
        int expectedVersion,
        string newStatus,
        Guid decidedBy,
        bool isSelfApproval,
        string? note,
        DateTimeOffset decidedAt,
        IReadOnlyList<LedgerEntryEntity> entries,
        IReadOnlyList<LotUpdate> updates,
        CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await using var transaction = await db.BeginTransactionAsync(ct);

        try
        {
            var affected = await db.ExecuteAsync(
                """
                UPDATE transfer_requests
                SET status = @status,
                    decided_at = @decidedAt,
                    decided_by = @decidedBy,
                    decision_note = @note,
                    is_self_approval = @isSelfApproval,
                    version = version + 1
                WHERE id = @id AND version = @expectedVersion AND status = 'Pending'
                """,
                new
                {
                    status = newStatus,
                    decidedAt,
                    decidedBy,
                    note,
                    isSelfApproval,
                    id = transferId,
                    expectedVersion
                },
                ct);

            if (affected != 1)
            {
                await transaction.RollbackAsync(ct);
                return false;
            }

            foreach (var update in updates)
            {
                var lotAffected = await db.ExecuteAsync(
                    """
                    UPDATE holiday_lots
                    SET remaining_hours = @remaining, version = version + 1
                    WHERE id = @id AND version = @expectedVersion
                    """,
                    new { remaining = update.NewRemainingHours, id = update.LotId, expectedVersion = update.ExpectedVersion },
                    ct);

                if (lotAffected != 1)
                {
                    throw new InvalidOperationException($"Lot {update.LotId} changed while deciding the transfer.");
                }
            }

            foreach (var entry in entries)
            {
                await db.InsertAsync(entry, token: ct);
            }

            await transaction.CommitAsync(ct);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }
}


