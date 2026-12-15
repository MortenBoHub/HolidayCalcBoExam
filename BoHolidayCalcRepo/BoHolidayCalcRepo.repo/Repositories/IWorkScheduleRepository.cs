using BoHolidayCalcRepo.repo.Entities;

namespace BoHolidayCalcRepo.repo.Repositories;

public interface IWorkScheduleRepository
{
    Task<List<WorkScheduleEntity>> GetByEmployeeAsync(Guid employeeId, CancellationToken ct = default);
    Task<List<WorkScheduleDayEntity>> GetDaysAsync(Guid scheduleId, CancellationToken ct = default);
    Task<bool> HasOverlapAsync(Guid employeeId, DateOnly from, DateOnly? to, CancellationToken ct = default);
    Task InsertWithDaysAsync(
        WorkScheduleEntity schedule,
        IReadOnlyList<WorkScheduleDayEntity> days,
        CancellationToken ct = default);
    Task CloseFromAsync(Guid employeeId, DateOnly newEffectiveFrom, CancellationToken ct = default);
}
