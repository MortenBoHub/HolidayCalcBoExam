using BoHolidayCalcRepo.repo.Entities;

namespace BoHolidayCalcRepo.repo.Repositories;

public interface IUserRepository
{
    Task<UserEntity?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<UserEntity?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<List<UserEntity>> GetAllAsync(CancellationToken ct = default);
    Task InsertAsync(UserEntity user, CancellationToken ct = default);
    Task UpdateAsync(UserEntity user, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
