namespace BoHolidayCalcService.service.Engine;

public static class BalanceEngine
{
    public static decimal CurrentBalance(IEnumerable<HolidayLot> lots) =>
        EngineMath.Round4(lots.Sum(l => l.RemainingHours));

    public static ProjectionResult Project(
        decimal currentHours,
        IEnumerable<AccrualEntry> accruals,
        IEnumerable<decimal> usage,
        IEnumerable<decimal> expiries,
        decimal hoursPerWorkingDay = 7.4m)
    {
        if (hoursPerWorkingDay <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(hoursPerWorkingDay),
                hoursPerWorkingDay,
                "Hours per working day must be positive.");
        }

        var accrued = EngineMath.Round4(accruals.Sum(a => a.Hours));
        var used = EngineMath.Round4(usage.Sum());
        var expired = EngineMath.Round4(expiries.Sum());
        var projected = EngineMath.Round4(currentHours + accrued - used - expired);

        return new ProjectionResult(
            EngineMath.Round4(currentHours),
            accrued,
            used,
            expired,
            projected,
            EngineMath.Round2(projected / hoursPerWorkingDay));
    }

    public static class DebtRules
    {
        public const int MaxDebtDaysWeeks1To5 = 5;

        public static bool IsDebtAllowed(HolidayAccount account) => account == HolidayAccount.Weeks1To5;

        public static decimal MaxDebtHours(decimal hoursPerWorkingDay, int maxDebtDays = MaxDebtDaysWeeks1To5)
        {
            if (hoursPerWorkingDay < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(hoursPerWorkingDay),
                    hoursPerWorkingDay,
                    "Hours per working day cannot be negative.");
            }

            if (maxDebtDays < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxDebtDays),
                    maxDebtDays,
                    "Max debt days cannot be negative.");
            }

            return EngineMath.Round4(hoursPerWorkingDay * maxDebtDays);
        }

        public static ValidationResult Validate(
            HolidayAccount account,
            decimal projectedBalanceAtAug31,
            decimal shortfallHours,
            decimal hoursPerWorkingDay,
            int maxDebtDays = MaxDebtDaysWeeks1To5)
        {
            var errors = new List<string>();

            if (account == HolidayAccount.Week6)
            {
                if (shortfallHours > 0)
                {
                    errors.Add("Week 6 cannot be used before it is earned.");
                }

                if (projectedBalanceAtAug31 < 0)
                {
                    errors.Add("Week 6 balance cannot be negative.");
                }
            }
            else
            {
                if (projectedBalanceAtAug31 < 0)
                {
                    errors.Add("Projected balance on 31 August must be at least 0.");
                }

                var maxDebtHours = MaxDebtHours(hoursPerWorkingDay, maxDebtDays);
                if (shortfallHours > maxDebtHours)
                {
                    errors.Add($"Debt cannot exceed {maxDebtDays} working days ({maxDebtHours} hours).");
                }
            }

            return new ValidationResult(errors.Count == 0, errors);
        }
    }
}
