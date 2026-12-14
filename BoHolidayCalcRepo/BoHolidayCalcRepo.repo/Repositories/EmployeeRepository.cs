using BoHolidayCalcRepo.repo.Entities;
using LinqToDB;
using LinqToDB.Async;

namespace BoHolidayCalcRepo.repo.Repositories;

public sealed class EmployeeRepository : IEmployeeRepository
{
    private readonly string _connectionString;

    public EmployeeRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<List<EmployeeEntity>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<EmployeeEntity>()
            .OrderBy(e => e.LastName)
            .ThenBy(e => e.FirstName)
            .ToListAsync(ct);
    }

    public async Task<EmployeeEntity?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<EmployeeEntity>().FirstOrDefaultAsync(e => e.Id == id, ct);
    }

    public async Task<EmployeeEntity?> GetByOrgEmailAsync(string orgEmail, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<EmployeeEntity>().FirstOrDefaultAsync(e => e.OrgEmail == orgEmail, ct);
    }

    public async Task InsertAsync(EmployeeEntity employee, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await db.InsertAsync(employee, token: ct);
    }

    public async Task UpdateAsync(EmployeeEntity employee, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await db.UpdateAsync(employee, token: ct);
    }

    public async Task CreateWithScheduleAsync(
        EmployeeEntity employee,
        WorkScheduleEntity schedule,
        IReadOnlyList<WorkScheduleDayEntity> scheduleDays,
        CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await using var transaction = await db.BeginTransactionAsync(ct);

        try
        {
            await db.InsertAsync(employee, token: ct);

            schedule.EmployeeId = employee.Id;
            await db.InsertAsync(schedule, token: ct);

            foreach (var day in scheduleDays)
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
