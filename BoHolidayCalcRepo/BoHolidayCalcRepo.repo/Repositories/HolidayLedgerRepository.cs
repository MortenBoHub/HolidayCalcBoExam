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
                    throw new InvalidOperationException($"Lot {update.LotId} changed while converting the schedule.");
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
