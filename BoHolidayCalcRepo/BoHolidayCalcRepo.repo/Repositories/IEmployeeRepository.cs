using BoHolidayCalcRepo.repo.Entities;

namespace BoHolidayCalcRepo.repo.Repositories;

public interface IEmployeeRepository
{
    Task<List<EmployeeEntity>> GetAllAsync(CancellationToken ct = default);
    Task<EmployeeEntity?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<EmployeeEntity?> GetByOrgEmailAsync(string orgEmail, CancellationToken ct = default);
    Task InsertAsync(EmployeeEntity employee, CancellationToken ct = default);
    Task UpdateAsync(EmployeeEntity employee, CancellationToken ct = default);
    Task CreateWithScheduleAsync(
        EmployeeEntity employee,
        WorkScheduleEntity schedule,
        IReadOnlyList<WorkScheduleDayEntity> scheduleDays,
        CancellationToken ct = default);
}
