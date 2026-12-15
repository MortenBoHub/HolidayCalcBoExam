using BoHolidayCalcRepo.repo.Entities;
using LinqToDB;
using LinqToDB.Async;

namespace BoHolidayCalcRepo.repo.Repositories;

public sealed class WorkScheduleRepository : IWorkScheduleRepository
{
    private readonly string _connectionString;

    public WorkScheduleRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<List<WorkScheduleEntity>> GetByEmployeeAsync(Guid employeeId, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<WorkScheduleEntity>()
            .Where(s => s.EmployeeId == employeeId)
            .OrderBy(s => s.EffectiveFrom)
            .ToListAsync(ct);
    }

    public async Task<List<WorkScheduleDayEntity>> GetDaysAsync(Guid scheduleId, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<WorkScheduleDayEntity>()
            .Where(d => d.ScheduleId == scheduleId)
            .OrderBy(d => d.Weekday)
            .ToListAsync(ct);
    }

    public async Task<bool> HasOverlapAsync(Guid employeeId, DateOnly from, DateOnly? to, CancellationToken ct = default)
    {
        var upperBound = to ?? new DateOnly(9999, 12, 31);
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<WorkScheduleEntity>()
            .AnyAsync(
                s => s.EmployeeId == employeeId
                     && s.EffectiveFrom < upperBound
                     && (s.EffectiveTo == null || s.EffectiveTo > from),
                ct);
    }

    public async Task CloseFromAsync(
        Guid employeeId,
        DateOnly newEffectiveFrom,
        CancellationToken ct = default)
    {
        var newEffectiveTo = newEffectiveFrom.AddDays(-1);
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await db.GetTable<WorkScheduleEntity>()
            .Where(s => s.EmployeeId == employeeId
                        && s.EffectiveFrom < newEffectiveFrom
                        && (s.EffectiveTo == null || s.EffectiveTo >= newEffectiveFrom))
            .Set(s => s.EffectiveTo, newEffectiveTo)
            .UpdateAsync(ct);
    }

    public async Task InsertWithDaysAsync(
        WorkScheduleEntity schedule,
        IReadOnlyList<WorkScheduleDayEntity> days,
        CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await using var transaction = await db.BeginTransactionAsync(ct);

        try
        {
            await db.InsertAsync(schedule, token: ct);
            foreach (var day in days)
            {
                day.ScheduleId = schedule.Id;
                await db.InsertAsync(day, token: ct);
            }

            await transaction.CommitAsync(ct);
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }
}
