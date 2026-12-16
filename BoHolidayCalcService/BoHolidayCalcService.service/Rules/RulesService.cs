using BoHolidayCalcRepo.repo.Entities;
using BoHolidayCalcRepo.repo.Repositories;
using BoHolidayCalcService.service.Common;

namespace BoHolidayCalcService.service.Rules;

public sealed record ResolvedRuleParameters(bool AllowTransfer, int TransferMaxDays, int MaxDebtDays, Guid? RuleSetId, string RuleSetVersion);
public sealed record RuleSetDto(Guid Id, string Name, string? PresetKey, bool IsActive, DateTimeOffset CreatedAt);
public sealed record RuleParameterDto(Guid Id, Guid RuleSetId, string Key, string Value, DateOnly EffectiveFrom);
public sealed record PresetDto(string Key, string Name, IReadOnlyList<PresetParameterDto> Parameters);
public sealed record PresetParameterDto(string Key, string Value);
public sealed record CreateRuleSetRequest(string Name, string? PresetKey, bool IsActive);
public sealed record AddRuleParameterRequest(string Key, string Value, DateOnly EffectiveFrom);
public sealed record CalendarDayDto(DateOnly Date, string Type, string? Label);
public sealed record UpsertCalendarDayRequest(DateOnly Date, string Type, string? Label);

public interface IRulesService
{
    Task SeedAsync(CancellationToken ct = default);
    Task<List<PresetDto>> GetPresetsAsync(CancellationToken ct = default);
    Task<List<RuleSetDto>> GetRuleSetsAsync(CancellationToken ct = default);
    Task<List<RuleParameterDto>> GetParametersAsync(Guid ruleSetId, CancellationToken ct = default);
    Task<RuleSetDto> CreateRuleSetAsync(CreateRuleSetRequest request, CancellationToken ct = default);
    Task<RuleParameterDto> AddParameterAsync(Guid ruleSetId, AddRuleParameterRequest request, CancellationToken ct = default);
    Task<ResolvedRuleParameters> ResolveAsync(DateOnly asOf, CancellationToken ct = default);
    Task<List<CalendarDayDto>> GetCalendarDaysAsync(int? year, CancellationToken ct = default);
    Task<CalendarDayDto> UpsertCalendarDayAsync(UpsertCalendarDayRequest request, CancellationToken ct = default);
    Task DeleteCalendarDayAsync(DateOnly date, CancellationToken ct = default);
}

public sealed class RulesService : IRulesService
{
    private readonly IRulesRepository _rules;
    private readonly IHolidayLedgerRepository _ledger;

    public RulesService(IRulesRepository rules, IHolidayLedgerRepository ledger)
    {
        _rules = rules;
        _ledger = ledger;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        await _rules.UpsertPresetAsync(new PresetEntity { Key = "ferieloven", Name = "Ferieloven" }, new[]
        {
            P("ferieloven", RuleParameterKeys.AllowTransfer, "false"),
            P("ferieloven", RuleParameterKeys.TransferMaxDays, "5"),
            P("ferieloven", RuleParameterKeys.MaxDebtDays, "5"),
        }, ct);
        await _rules.UpsertPresetAsync(new PresetEntity { Key = "kl-05-11", Name = "KL 05.11" }, new[]
        {
            P("kl-05-11", RuleParameterKeys.AllowTransfer, "false"),
            P("kl-05-11", RuleParameterKeys.TransferMaxDays, "5"),
            P("kl-05-11", RuleParameterKeys.MaxDebtDays, "5"),
        }, ct);
        await _rules.UpsertPresetAsync(new PresetEntity { Key = "industriens-overenskomst", Name = "Industriens Overenskomst" }, new[]
        {
            P("industriens-overenskomst", RuleParameterKeys.AllowTransfer, "false"),
            P("industriens-overenskomst", RuleParameterKeys.TransferMaxDays, "5"),
            P("industriens-overenskomst", RuleParameterKeys.MaxDebtDays, "5"),
        }, ct);

        await _rules.EnsureActiveRuleSetAsync(ct);
    }

    public async Task<List<PresetDto>> GetPresetsAsync(CancellationToken ct = default)
    {
        var presets = await _rules.GetPresetsAsync(ct);
        var result = new List<PresetDto>(presets.Count);
        foreach (var preset in presets)
        {
            var parameters = await _rules.GetPresetParametersAsync(preset.Key, ct);
            result.Add(new PresetDto(preset.Key, preset.Name, parameters.Select(p => new PresetParameterDto(p.Key, p.Value)).ToList()));
        }
        return result;
    }

    public async Task<List<RuleSetDto>> GetRuleSetsAsync(CancellationToken ct = default)
        => (await _rules.GetRuleSetsAsync(ct)).Select(ToDto).ToList();

    public async Task<List<RuleParameterDto>> GetParametersAsync(Guid ruleSetId, CancellationToken ct = default)
    {
        _ = await _rules.GetRuleSetAsync(ruleSetId, ct) ?? throw new AppErrorException(404, $"Rule set {ruleSetId} not found.");
        return (await _rules.GetParametersAsync(ruleSetId, ct)).Select(p => new RuleParameterDto(p.Id, p.RuleSetId, p.Key, p.Value, p.EffectiveFrom)).ToList();
    }

    public async Task<RuleSetDto> CreateRuleSetAsync(CreateRuleSetRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new AppErrorException(400, "Rule set name is required.");

        var entity = new RuleSetEntity
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            PresetKey = string.IsNullOrWhiteSpace(request.PresetKey) ? null : request.PresetKey.Trim(),
            IsActive = request.IsActive,
            CreatedAt = DateTimeOffset.UtcNow
        };
        await _rules.InsertRuleSetAsync(entity, ct);

        if (!string.IsNullOrWhiteSpace(entity.PresetKey))
        {
            var presetParams = await _rules.GetPresetParametersAsync(entity.PresetKey, ct);
            foreach (var p in presetParams)
            {
                await _rules.InsertRuleParameterAsync(new RuleParameterEntity
                {
                    Id = Guid.NewGuid(),
                    RuleSetId = entity.Id,
                    Key = p.Key,
                    Value = p.Value,
                    EffectiveFrom = new DateOnly(2020, 1, 1)
                }, ct);
            }
        }

        return ToDto(entity);
    }

    public async Task<RuleParameterDto> AddParameterAsync(Guid ruleSetId, AddRuleParameterRequest request, CancellationToken ct = default)
    {
        _ = await _rules.GetRuleSetAsync(ruleSetId, ct) ?? throw new AppErrorException(404, $"Rule set {ruleSetId} not found.");
        if (string.IsNullOrWhiteSpace(request.Key)) throw new AppErrorException(400, "Parameter key is required.");
        if (string.IsNullOrWhiteSpace(request.Value)) throw new AppErrorException(400, "Parameter value is required.");

        var existing = (await _rules.GetParametersAsync(ruleSetId, ct))
            .FirstOrDefault(p => string.Equals(p.Key, request.Key.Trim(), StringComparison.OrdinalIgnoreCase) && p.EffectiveFrom == request.EffectiveFrom);
        if (existing is not null)
        {
            return new RuleParameterDto(existing.Id, existing.RuleSetId, existing.Key, existing.Value, existing.EffectiveFrom);
        }

        var entity = new RuleParameterEntity
        {
            Id = Guid.NewGuid(),
            RuleSetId = ruleSetId,
            Key = request.Key.Trim(),
            Value = request.Value.Trim(),
            EffectiveFrom = request.EffectiveFrom
        };
        await _rules.InsertRuleParameterAsync(entity, ct);
        return new RuleParameterDto(entity.Id, entity.RuleSetId, entity.Key, entity.Value, entity.EffectiveFrom);
    }

    public async Task<ResolvedRuleParameters> ResolveAsync(DateOnly asOf, CancellationToken ct = default)
    {
        var active = await _rules.GetActiveRuleSetAsync(ct);
        if (active is null)
        {
            return new ResolvedRuleParameters(false, 5, 5, null, "v1");
        }

        var parameters = await _rules.GetParametersAsync(active.Id, ct);
        string Resolve(string key, string fallback)
        {
            return parameters
                .Where(p => string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase) && p.EffectiveFrom <= asOf)
                .OrderByDescending(p => p.EffectiveFrom)
                .Select(p => p.Value)
                .FirstOrDefault() ?? fallback;
        }

        var allowTransfer = bool.TryParse(Resolve(RuleParameterKeys.AllowTransfer, "false"), out var at) && at;
        var transferMaxDays = int.TryParse(Resolve(RuleParameterKeys.TransferMaxDays, "5"), out var tmd) ? tmd : 5;
        var maxDebtDays = int.TryParse(Resolve(RuleParameterKeys.MaxDebtDays, "5"), out var mdd) ? mdd : 5;
        return new ResolvedRuleParameters(allowTransfer, transferMaxDays, maxDebtDays, active.Id, active.Name);
    }

    public async Task<List<CalendarDayDto>> GetCalendarDaysAsync(int? year, CancellationToken ct = default)
    {
        var items = await _ledger.GetAllCalendarDaysAsync(ct);
        if (year.HasValue)
            items = items.Where(d => d.Date.Year == year.Value).ToList();
        return items.Select(d => new CalendarDayDto(d.Date, d.Type, d.Label)).ToList();
    }

    public async Task<CalendarDayDto> UpsertCalendarDayAsync(UpsertCalendarDayRequest request, CancellationToken ct = default)
    {
        if (request.Date == default) throw new AppErrorException(400, "Date is required.");
        if (request.Type is not (CalendarDayTypes.Working or CalendarDayTypes.PublicHoliday or CalendarDayTypes.CompanyDayOff))
            throw new AppErrorException(400, "Invalid calendar day type.");

        var entity = new CalendarDayEntity { Date = request.Date, Type = request.Type, Label = string.IsNullOrWhiteSpace(request.Label) ? null : request.Label.Trim() };
        await _ledger.UpsertCalendarDayAsync(entity, ct);
        return new CalendarDayDto(entity.Date, entity.Type, entity.Label);
    }

    public async Task DeleteCalendarDayAsync(DateOnly date, CancellationToken ct = default)
    {
        var deleted = await _ledger.DeleteCalendarDayAsync(date, ct);
        if (!deleted) throw new AppErrorException(404, $"Calendar day {date:yyyy-MM-dd} not found.");
    }

    private static PresetParameterEntity P(string presetKey, string key, string value)
        => new() { Id = Guid.NewGuid(), PresetKey = presetKey, Key = key, Value = value };

    private static RuleSetDto ToDto(RuleSetEntity e) => new(e.Id, e.Name, e.PresetKey, e.IsActive, e.CreatedAt);
}
