using BoHolidayCalcRepo.repo.Entities;
using LinqToDB;
using LinqToDB.Async;

namespace BoHolidayCalcRepo.repo.Repositories;

public interface IRulesRepository
{
    Task<List<PresetEntity>> GetPresetsAsync(CancellationToken ct = default);
    Task<List<PresetParameterEntity>> GetPresetParametersAsync(string presetKey, CancellationToken ct = default);
    Task<List<RuleSetEntity>> GetRuleSetsAsync(CancellationToken ct = default);
    Task<RuleSetEntity?> GetRuleSetAsync(Guid id, CancellationToken ct = default);
    Task<RuleSetEntity?> GetActiveRuleSetAsync(CancellationToken ct = default);
    Task InsertRuleSetAsync(RuleSetEntity entity, CancellationToken ct = default);
    Task InsertRuleParameterAsync(RuleParameterEntity entity, CancellationToken ct = default);
    Task<List<RuleParameterEntity>> GetParametersAsync(Guid ruleSetId, CancellationToken ct = default);
    Task<List<RuleParameterEntity>> GetAllParametersAsync(CancellationToken ct = default);
    Task UpsertPresetAsync(PresetEntity preset, IReadOnlyList<PresetParameterEntity> parameters, CancellationToken ct = default);
    Task EnsureActiveRuleSetAsync(CancellationToken ct = default);
}

public sealed class RulesRepository : IRulesRepository
{
    private readonly string _connectionString;
    public RulesRepository(string connectionString) => _connectionString = connectionString;

    public async Task<List<PresetEntity>> GetPresetsAsync(CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<PresetEntity>().OrderBy(p => p.Name).ToListAsync(ct);
    }

    public async Task<List<PresetParameterEntity>> GetPresetParametersAsync(string presetKey, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<PresetParameterEntity>().Where(p => p.PresetKey == presetKey).OrderBy(p => p.Key).ToListAsync(ct);
    }

    public async Task<List<RuleSetEntity>> GetRuleSetsAsync(CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<RuleSetEntity>().OrderByDescending(r => r.CreatedAt).ToListAsync(ct);
    }

    public async Task<RuleSetEntity?> GetRuleSetAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<RuleSetEntity>().FirstOrDefaultAsync(r => r.Id == id, ct);
    }

    public async Task<RuleSetEntity?> GetActiveRuleSetAsync(CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<RuleSetEntity>()
            .Where(r => r.IsActive)
            .OrderByDescending(r => r.CreatedAt)
            .FirstOrDefaultAsync(ct);
    }

    public async Task InsertRuleSetAsync(RuleSetEntity entity, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await db.InsertAsync(entity, token: ct);
    }

    public async Task InsertRuleParameterAsync(RuleParameterEntity entity, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        await db.InsertAsync(entity, token: ct);
    }

    public async Task<List<RuleParameterEntity>> GetParametersAsync(Guid ruleSetId, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<RuleParameterEntity>()
            .Where(p => p.RuleSetId == ruleSetId)
            .OrderBy(p => p.Key).ThenBy(p => p.EffectiveFrom)
            .ToListAsync(ct);
    }

    public async Task<List<RuleParameterEntity>> GetAllParametersAsync(CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        return await db.GetTable<RuleParameterEntity>().OrderBy(p => p.Key).ThenBy(p => p.EffectiveFrom).ToListAsync(ct);
    }

    public async Task UpsertPresetAsync(PresetEntity preset, IReadOnlyList<PresetParameterEntity> parameters, CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        var existing = await db.GetTable<PresetEntity>().FirstOrDefaultAsync(p => p.Key == preset.Key, ct);
        if (existing is null)
            await db.InsertAsync(preset, token: ct);
        else
            await db.UpdateAsync(preset, token: ct);

        foreach (var param in parameters)
        {
            var exists = await db.GetTable<PresetParameterEntity>()
                .AnyAsync(p => p.PresetKey == param.PresetKey && p.Key == param.Key, ct);
            if (!exists)
                await db.InsertAsync(param, token: ct);
        }
    }

    public async Task EnsureActiveRuleSetAsync(CancellationToken ct = default)
    {
        await using var db = new HolidayCalcDataConnection(_connectionString);
        var active = await db.GetTable<RuleSetEntity>().FirstOrDefaultAsync(r => r.IsActive, ct);
        if (active is not null) return;

        var now = DateTimeOffset.UtcNow;
        var ruleSet = new RuleSetEntity
        {
            Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
            Name = "Default (Ferieloven)",
            PresetKey = "ferieloven",
            IsActive = true,
            CreatedAt = now
        };
        await db.InsertAsync(ruleSet, token: ct);

        var defaults = new (string Key, string Value)[]
        {
            (RuleParameterKeys.AllowTransfer, "false"),
            (RuleParameterKeys.TransferMaxDays, "5"),
            (RuleParameterKeys.MaxDebtDays, "5")
        };

        foreach (var (key, value) in defaults)
        {
            await db.InsertAsync(new RuleParameterEntity
            {
                Id = Guid.NewGuid(),
                RuleSetId = ruleSet.Id,
                Key = key,
                Value = value,
                EffectiveFrom = new DateOnly(2020, 1, 1)
            }, token: ct);
        }
    }
}
