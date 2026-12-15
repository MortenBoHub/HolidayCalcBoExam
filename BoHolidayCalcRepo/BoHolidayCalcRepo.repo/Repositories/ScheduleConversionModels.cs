using BoHolidayCalcRepo.repo.Entities;

namespace BoHolidayCalcRepo.repo.Repositories;

public sealed record RequestCostUpdate(Guid RequestId, int ExpectedVersion, decimal NewCostHours);

public sealed record ScheduleConversionBatch(
    IReadOnlyList<LotUpdate> LotUpdates,
    IReadOnlyList<RequestCostUpdate> RequestUpdates,
    IReadOnlyList<LedgerEntryEntity> LedgerEntries);
