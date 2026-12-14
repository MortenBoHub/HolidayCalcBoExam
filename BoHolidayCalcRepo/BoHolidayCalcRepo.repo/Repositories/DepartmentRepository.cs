using BoHolidayCalcRepo.repo.Entities;
using LinqToDB;
using LinqToDB.Async;

namespace BoHolidayCalcRepo.repo.Repositories;

public sealed class DepartmentRepository : IDepartmentRepository
{
    private readonly string _connectionString;

    public DepartmentRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<List<DepartmentEntity>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<DepartmentEntity>()
            .OrderBy(d => d.Name)
            .ToListAsync(ct);
    }

    public async Task<DepartmentEntity?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<DepartmentEntity>().FirstOrDefaultAsync(d => d.Id == id, ct);
    }

    public async Task<DepartmentEntity?> GetByNameAsync(string name, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<DepartmentEntity>().FirstOrDefaultAsync(d => d.Name == name, ct);
    }

    public async Task InsertAsync(DepartmentEntity department, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await db.InsertAsync(department, token: ct);
    }
}
