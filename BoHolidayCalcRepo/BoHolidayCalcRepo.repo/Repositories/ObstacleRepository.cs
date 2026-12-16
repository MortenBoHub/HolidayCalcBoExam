using BoHolidayCalcRepo.repo.Entities;
using LinqToDB;
using LinqToDB.Async;

namespace BoHolidayCalcRepo.repo.Repositories;

public interface IObstacleRepository
{
    Task<List<ObstacleEntity>> GetAllAsync(CancellationToken ct = default);
    Task<List<ObstacleEntity>> GetByEmployeeAsync(Guid employeeId, CancellationToken ct = default);
    Task<ObstacleEntity?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task InsertAsync(ObstacleEntity entity, ObstacleAuditEntity audit, CancellationToken ct = default);
    Task UpdateAsync(ObstacleEntity entity, ObstacleAuditEntity audit, CancellationToken ct = default);
    Task<List<ObstacleAuditEntity>> GetAuditAsync(Guid obstacleId, CancellationToken ct = default);
}

public sealed class ObstacleRepository : IObstacleRepository
{
    private readonly string _connectionString;
    public ObstacleRepository(string connectionString) => _connectionString = connectionString;

    public async Task<List<ObstacleEntity>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<ObstacleEntity>().OrderByDescending(o => o.CreatedAt).ToListAsync(ct);
    }

    public async Task<List<ObstacleEntity>> GetByEmployeeAsync(Guid employeeId, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<ObstacleEntity>().Where(o => o.EmployeeId == employeeId).OrderByDescending(o => o.CreatedAt).ToListAsync(ct);
    }

    public async Task<ObstacleEntity?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<ObstacleEntity>().FirstOrDefaultAsync(o => o.Id == id, ct);
    }

    public async Task InsertAsync(ObstacleEntity entity, ObstacleAuditEntity audit, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await using var tx = await db.BeginTransactionAsync(ct);
        try
        {
            await db.InsertAsync(entity, token: ct);
            await db.InsertAsync(audit, token: ct);
            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task UpdateAsync(ObstacleEntity entity, ObstacleAuditEntity audit, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await using var tx = await db.BeginTransactionAsync(ct);
        try
        {
            await db.UpdateAsync(entity, token: ct);
            await db.InsertAsync(audit, token: ct);
            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<List<ObstacleAuditEntity>> GetAuditAsync(Guid obstacleId, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<ObstacleAuditEntity>().Where(a => a.ObstacleId == obstacleId).OrderBy(a => a.CreatedAt).ToListAsync(ct);
    }
}
