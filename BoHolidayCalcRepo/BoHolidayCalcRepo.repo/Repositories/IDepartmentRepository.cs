using BoHolidayCalcRepo.repo.Entities;

namespace BoHolidayCalcRepo.repo.Repositories;

public interface IDepartmentRepository
{
    Task<List<DepartmentEntity>> GetAllAsync(CancellationToken ct = default);
    Task<DepartmentEntity?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<DepartmentEntity?> GetByNameAsync(string name, CancellationToken ct = default);
    Task InsertAsync(DepartmentEntity department, CancellationToken ct = default);
}
