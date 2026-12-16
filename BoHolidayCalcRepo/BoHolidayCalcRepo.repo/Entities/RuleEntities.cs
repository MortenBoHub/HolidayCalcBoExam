using LinqToDB.Mapping;

namespace BoHolidayCalcRepo.repo.Entities;

[Table("rule_sets")]
public sealed class RuleSetEntity
{
    [PrimaryKey, Column("id")]
    public Guid Id { get; set; }

    [Column("name"), NotNull]
    public string Name { get; set; } = string.Empty;

    [Column("preset_key")]
    public string? PresetKey { get; set; }

    [Column("is_active"), NotNull]
    public bool IsActive { get; set; }

    [Column("created_at"), NotNull]
    public DateTimeOffset CreatedAt { get; set; }
}

[Table("rule_parameters")]
public sealed class RuleParameterEntity
{
    [PrimaryKey, Column("id")]
    public Guid Id { get; set; }

    [Column("rule_set_id"), NotNull]
    public Guid RuleSetId { get; set; }

    [Column("key"), NotNull]
    public string Key { get; set; } = string.Empty;

    [Column("value"), NotNull]
    public string Value { get; set; } = string.Empty;

    [Column("effective_from"), NotNull]
    public DateOnly EffectiveFrom { get; set; }
}

[Table("presets")]
public sealed class PresetEntity
{
    [PrimaryKey, Column("key")]
    public string Key { get; set; } = string.Empty;

    [Column("name"), NotNull]
    public string Name { get; set; } = string.Empty;
}

[Table("preset_parameters")]
public sealed class PresetParameterEntity
{
    [PrimaryKey, Column("id")]
    public Guid Id { get; set; }

    [Column("preset_key"), NotNull]
    public string PresetKey { get; set; } = string.Empty;

    [Column("key"), NotNull]
    public string Key { get; set; } = string.Empty;

    [Column("value"), NotNull]
    public string Value { get; set; } = string.Empty;
}

public static class RuleParameterKeys
{
    public const string AllowTransfer = "AllowTransfer";
    public const string TransferMaxDays = "TransferMaxDays";
    public const string MaxDebtDays = "MaxDebtDays";
}
