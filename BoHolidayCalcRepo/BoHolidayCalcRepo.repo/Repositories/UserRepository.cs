using BoHolidayCalcRepo.repo.Entities;
using LinqToDB;
using LinqToDB.Async;

namespace BoHolidayCalcRepo.repo.Repositories;

public sealed class UserRepository : IUserRepository
{
    private readonly string _connectionString;

    public UserRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<UserEntity?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<UserEntity>()
            .FirstOrDefaultAsync(u => u.Email == email, ct);
    }

    public async Task<UserEntity?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<UserEntity>()
            .FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    public async Task<List<UserEntity>> GetAllAsync(CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<UserEntity>().ToListAsync(ct);
    }

    public async Task InsertAsync(UserEntity user, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await db.InsertAsync(user, token: ct);
    }

    public async Task UpdateAsync(UserEntity user, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await db.UpdateAsync(user, token: ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await db.GetTable<UserEntity>().Where(u => u.Id == id).DeleteAsync(ct);
    }
}
