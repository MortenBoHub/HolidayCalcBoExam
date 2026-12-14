namespace BoHolidayCalcService.service.Engine;

public static class ConsumptionEngine
{
    public static ConsumptionResult Consume(
        IReadOnlyList<HolidayLot> lots,
        HolidayAccount account,
        DateOnly date,
        decimal hours)
    {
        if (hours < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(hours), hours, "Consumed hours cannot be negative.");
        }

        var working = lots.Select(l => l with { }).ToList();
        if (hours == 0)
        {
            return new ConsumptionResult([], 0m, working);
        }

        var eligible = working
            .Where(l => IsEligible(l, account, date))
            .OrderBy(l => l.ExpiryDate)
            .ThenBy(l => l.EarnedMonth)
            .ThenBy(l => l.Id)
            .ToList();

        var allocations = new List<LotAllocation>();
        var remaining = EngineMath.Round4(hours);

        foreach (var lot in eligible)
        {
            if (remaining <= 0)
            {
                break;
            }

            var used = EngineMath.Round4(Math.Min(lot.RemainingHours, remaining));
            if (used <= 0)
            {
                continue;
            }

            var updated = lot with
            {
                RemainingHours = EngineMath.Round4(Math.Max(0, lot.RemainingHours - used))
            };

            var index = working.FindIndex(l => l.Id == lot.Id);
            if (index >= 0)
            {
                working[index] = updated;
            }

            allocations.Add(new LotAllocation(lot.Id, used));
            remaining = EngineMath.Round4(remaining - used);
        }

        return new ConsumptionResult(
            allocations,
            EngineMath.Round4(Math.Max(0, remaining)),
            working);
    }

    private static bool IsEligible(HolidayLot lot, HolidayAccount account, DateOnly date)
    {
        if (lot.Account != account || lot.RemainingHours <= 0)
        {
            return false;
        }

        if (date < lot.UsageStart || date > lot.ExpiryDate)
        {
            return false;
        }

        return account switch
        {
            HolidayAccount.Weeks1To5 => lot.EarnedMonth <= new DateOnly(date.Year, date.Month, 1),
            HolidayAccount.Week6 => true,
            _ => false
        };
    }
}
