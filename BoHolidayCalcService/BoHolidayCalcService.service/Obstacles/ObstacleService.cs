using BoHolidayCalcRepo.repo.Entities;
using BoHolidayCalcRepo.repo.Repositories;
using BoHolidayCalcService.service.Common;
using BoHolidayCalcService.service.Engine;

namespace BoHolidayCalcService.service.Obstacles;

public sealed record ObstacleDto(Guid Id, Guid EmployeeId, Guid? RequestId, string Type, DateOnly StartDate, DateOnly EndDate, bool Documented, string CostBearer, decimal ReplacementHours, decimal ReturnedHours, string Status, string? Note, DateTimeOffset CreatedAt);
public sealed record ObstacleAuditDto(Guid Id, string Action, Guid? ActorUserId, string? Details, DateTimeOffset CreatedAt);
public sealed record ObstacleDetailDto(ObstacleDto Obstacle, IReadOnlyList<ObstacleAuditDto> Audit);
public sealed record CreateObstacleRequest(Guid EmployeeId, Guid? RequestId, string Type, DateOnly StartDate, DateOnly EndDate, bool Documented, string CostBearer, string? Note);
public sealed record ReturnObstacleHoursRequest(decimal Hours, HolidayAccount Account, string? Note);
public sealed record RecordReplacementRequest(decimal Hours, string? Note);

public interface IObstacleService
{
    Task<List<ObstacleDto>> GetAsync(Guid? employeeId, CancellationToken ct = default);
    Task<ObstacleDetailDto> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<ObstacleDto> CreateAsync(CreateObstacleRequest request, Guid actorUserId, CancellationToken ct = default);
    Task<ObstacleDto> ReturnHoursAsync(Guid id, ReturnObstacleHoursRequest request, Guid actorUserId, CancellationToken ct = default);
    Task<ObstacleDto> RecordReplacementAsync(Guid id, RecordReplacementRequest request, Guid actorUserId, CancellationToken ct = default);
}

public sealed class ObstacleService : IObstacleService
{
    private readonly IObstacleRepository _repo;
    private readonly IEmployeeRepository _employees;
    private readonly IHolidayLedgerRepository _ledger;
    private readonly IClock _clock;

    public ObstacleService(IObstacleRepository repo, IEmployeeRepository employees, IHolidayLedgerRepository ledger, IClock clock)
    {
        _repo = repo;
        _employees = employees;
        _ledger = ledger;
        _clock = clock;
    }

    public async Task<List<ObstacleDto>> GetAsync(Guid? employeeId, CancellationToken ct = default)
    {
        var items = employeeId.HasValue ? await _repo.GetByEmployeeAsync(employeeId.Value, ct) : await _repo.GetAllAsync(ct);
        return items.Select(ToDto).ToList();
    }

    public async Task<ObstacleDetailDto> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var entity = await _repo.GetByIdAsync(id, ct) ?? throw new AppErrorException(404, $"Obstacle {id} not found.");
        var audit = await _repo.GetAuditAsync(id, ct);
        return new ObstacleDetailDto(ToDto(entity), audit.Select(a => new ObstacleAuditDto(a.Id, a.Action, a.ActorUserId, a.Details, a.CreatedAt)).ToList());
    }

    public async Task<ObstacleDto> CreateAsync(CreateObstacleRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        _ = await _employees.GetByIdAsync(request.EmployeeId, ct) ?? throw new AppErrorException(404, $"Employee {request.EmployeeId} not found.");
        if (!ObstacleTypes.Allowed.Contains(request.Type)) throw new AppErrorException(400, "Invalid obstacle type.");
        if (request.EndDate < request.StartDate) throw new AppErrorException(400, "End date cannot be before start date.");
        if (string.IsNullOrWhiteSpace(request.CostBearer)) throw new AppErrorException(400, "Cost bearer is required.");

        var now = DateTimeOffset.UtcNow;
        var entity = new ObstacleEntity
        {
            Id = Guid.NewGuid(),
            EmployeeId = request.EmployeeId,
            RequestId = request.RequestId,
            Type = request.Type.Trim(),
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Documented = request.Documented,
            CostBearer = request.CostBearer.Trim(),
            ReplacementHours = 0,
            ReturnedHours = 0,
            Status = ObstacleStatuses.Open,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            CreatedBy = actorUserId,
            CreatedAt = now
        };
        var audit = Audit(entity.Id, "Created", actorUserId, now, $"type={entity.Type}; documented={entity.Documented}; costBearer={entity.CostBearer}");
        await _repo.InsertAsync(entity, audit, ct);
        return ToDto(entity);
    }

    public async Task<ObstacleDto> ReturnHoursAsync(Guid id, ReturnObstacleHoursRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        if (request.Hours <= 0) throw new AppErrorException(400, "Hours must be greater than 0.");
        var entity = await _repo.GetByIdAsync(id, ct) ?? throw new AppErrorException(404, $"Obstacle {id} not found.");

        var lots = (await _ledger.GetLotsByEmployeeAsync(entity.EmployeeId, ct))
            .Where(l => l.Account == request.Account.ToString() && l.ExpiryDate >= _clock.Today)
            .OrderByDescending(l => l.EarnedMonth)
            .ToList();
        var target = lots.FirstOrDefault() ?? throw new AppErrorException(409, "No active lot found for the selected account.");

        await _ledger.ApplyLotAdjustmentAsync(target.Id, target.Version, EngineMath.Round4(target.RemainingHours + request.Hours), new LedgerEntryEntity
        {
            Id = Guid.NewGuid(),
            EmployeeId = entity.EmployeeId,
            RequestId = entity.RequestId,
            LotId = target.Id,
            Account = target.Account,
            EntryType = "Adjustment",
            Hours = EngineMath.Round4(request.Hours),
            OccurredOn = _clock.Today,
            CreatedBy = actorUserId,
            Note = string.IsNullOrWhiteSpace(request.Note) ? $"Obstacle return ({entity.Type})" : request.Note.Trim(),
            RuleSetVersion = "v1",
            CreatedAt = DateTimeOffset.UtcNow,
            Version = 0
        }, ct);

        entity.ReturnedHours = EngineMath.Round4(entity.ReturnedHours + request.Hours);
        entity.Status = ObstacleStatuses.Resolved;
        entity.UpdatedAt = DateTimeOffset.UtcNow;
        entity.UpdatedBy = actorUserId;
        var audit = Audit(entity.Id, "ReturnedHours", actorUserId, entity.UpdatedAt.Value, $"hours={request.Hours}; account={request.Account}; note={request.Note}");
        await _repo.UpdateAsync(entity, audit, ct);
        return ToDto(entity);
    }

    public async Task<ObstacleDto> RecordReplacementAsync(Guid id, RecordReplacementRequest request, Guid actorUserId, CancellationToken ct = default)
    {
        if (request.Hours < 0) throw new AppErrorException(400, "Replacement hours cannot be negative.");
        var entity = await _repo.GetByIdAsync(id, ct) ?? throw new AppErrorException(404, $"Obstacle {id} not found.");
        entity.ReplacementHours = EngineMath.Round4(request.Hours);
        entity.UpdatedAt = DateTimeOffset.UtcNow;
        entity.UpdatedBy = actorUserId;
        if (entity.Status == ObstacleStatuses.Open) entity.Status = ObstacleStatuses.Resolved;
        var audit = Audit(entity.Id, "RecordedReplacement", actorUserId, entity.UpdatedAt.Value, $"hours={request.Hours}; note={request.Note}");
        await _repo.UpdateAsync(entity, audit, ct);
        return ToDto(entity);
    }

    private static ObstacleDto ToDto(ObstacleEntity o) => new(o.Id, o.EmployeeId, o.RequestId, o.Type, o.StartDate, o.EndDate, o.Documented, o.CostBearer, o.ReplacementHours, o.ReturnedHours, o.Status, o.Note, o.CreatedAt);
    private static ObstacleAuditEntity Audit(Guid obstacleId, string action, Guid? actor, DateTimeOffset now, string? details)
        => new() { Id = Guid.NewGuid(), ObstacleId = obstacleId, Action = action, ActorUserId = actor, Details = details, CreatedAt = now };
}
