using BoHolidayCalcRepo.repo.Entities;
using BoHolidayCalcRepo.repo.Repositories;
using BoHolidayCalcService.service.Engine;
using BoHolidayCalcService.service.Requests;
using BoHolidayCalcService.service.Rules;
using Xunit;

namespace BoHolidayCalcTests.Integration;

[Trait("Category", "Integration")]
public sealed class ExpiryAndRulesIntegrationTests
{
    private static string Conn() => Environment.GetEnvironmentVariable("HOLIDAYCALC_DB")
        ?? "Host=localhost;Port=5433;Database=boholidaycalc;Username=boholidaycalc;Password=boholidaycalc";

    [Fact]
    public async Task LazyExpiry_ExpiresDueLots_Idempotently_AndRecordsLedger()
    {
        var cs = Conn();
        var departments = new DepartmentRepository(cs);
        var employees = new EmployeeRepository(cs);
        var users = new UserRepository(cs);
        var schedules = new WorkScheduleRepository(cs);
        var ledger = new HolidayLedgerRepository(cs);
        var rulesRepo = new RulesRepository(cs);
        var rules = new RulesService(rulesRepo, ledger);
        await rules.SeedAsync();

        var department = await departments.GetByNameAsync("Erhverv") ?? throw new InvalidOperationException("Seed department missing.");
        var owner = await users.GetByEmailAsync("owner@businessesbjerg.com") ?? throw new InvalidOperationException("Seed owner missing.");

        var suffix = Guid.NewGuid().ToString("N")[..8];
        var employee = new EmployeeEntity
        {
            Id = Guid.NewGuid(),
            FirstName = "Expiry",
            LastName = suffix,
            OrgEmail = $"expiry{suffix}@businessesbjerg.com",
            DepartmentId = department.Id,
            EmploymentType = EmploymentTypes.FullTime,
            EmploymentStart = new DateOnly(2025, 1, 1),
            EmploymentEnd = null,
            IsActive = true
        };
        var schedule = new WorkScheduleEntity { Id = Guid.NewGuid(), EffectiveFrom = new DateOnly(2025, 1, 1), EffectiveTo = null, Label = "Standard" };
        var days = Enumerable.Range(1, 5).Select(d => new WorkScheduleDayEntity { Id = Guid.NewGuid(), Weekday = (short)d, StartTime = TimeSpan.FromHours(8), EndTime = TimeSpan.FromHours(16) }).ToArray();
        await employees.CreateWithScheduleAsync(employee, schedule, days);

        // Before expiry: balance materialized.
        var beforeService = new RequestService(employees, users, schedules, ledger, new FakeClock(new DateOnly(2026, 8, 30)), rules: rules);
        var before = await beforeService.GetBalanceAsync(employee.Id);
        Assert.True(before.Hours > 0);

        // After expiry date for 2024/2025 holiday-year lots (expiry 2026-08-31), lazy read should expire them.
        var afterService = new RequestService(employees, users, schedules, ledger, new FakeClock(new DateOnly(2026, 9, 1)), rules: rules);
        var after = await afterService.GetBalanceAsync(employee.Id);

        var expiredLots = after.Lots.Where(l => l.ExpiryDate <= new DateOnly(2026, 9, 1)).ToList();
        Assert.NotEmpty(expiredLots);
        Assert.All(expiredLots, l => Assert.Equal(0m, l.RemainingHours));

        var ledgerEntries = await afterService.GetLedgerAsync(employee.Id);
        var expiryEntries = ledgerEntries.Where(e => e.EntryType == LedgerEntryTypes.Expiry).ToList();
        Assert.NotEmpty(expiryEntries);
        Assert.All(expiryEntries, e => Assert.True(e.Hours < 0));

        // Idempotent: second read/admin trigger does not create duplicate expiry entries.
        var countBefore = expiryEntries.Count;
        var adminResult = await afterService.ExpireDueLotsAsync(employee.Id, owner.Id);
        var ledgerAfterSecond = await afterService.GetLedgerAsync(employee.Id);
        var expiryAfterSecond = ledgerAfterSecond.Count(e => e.EntryType == LedgerEntryTypes.Expiry);
        Assert.Equal(countBefore, expiryAfterSecond);
        Assert.True(adminResult.ExpiredLots >= 0);
    }

    [Fact]
    public async Task FutureRuleChange_DoesNotAffectExistingHistory()
    {
        var cs = Conn();
        var departments = new DepartmentRepository(cs);
        var employees = new EmployeeRepository(cs);
        var users = new UserRepository(cs);
        var schedules = new WorkScheduleRepository(cs);
        var ledger = new HolidayLedgerRepository(cs);
        var rulesRepo = new RulesRepository(cs);
        var rules = new RulesService(rulesRepo, ledger);
        await rules.SeedAsync();

        var department = await departments.GetByNameAsync("Erhverv") ?? throw new InvalidOperationException("Seed department missing.");
        var owner = await users.GetByEmailAsync("owner@businessesbjerg.com") ?? throw new InvalidOperationException("Seed owner missing.");

        var suffix = Guid.NewGuid().ToString("N")[..8];
        var employee = new EmployeeEntity
        {
            Id = Guid.NewGuid(),
            FirstName = "Rules",
            LastName = suffix,
            OrgEmail = $"rules{suffix}@businessesbjerg.com",
            DepartmentId = department.Id,
            EmploymentType = EmploymentTypes.FullTime,
            EmploymentStart = new DateOnly(2026, 1, 1),
            EmploymentEnd = null,
            IsActive = true
        };
        var schedule = new WorkScheduleEntity { Id = Guid.NewGuid(), EffectiveFrom = new DateOnly(2026, 1, 1), EffectiveTo = null, Label = "Standard" };
        var days = Enumerable.Range(1, 5).Select(d => new WorkScheduleDayEntity { Id = Guid.NewGuid(), Weekday = (short)d, StartTime = TimeSpan.FromHours(8), EndTime = TimeSpan.FromHours(16) }).ToArray();
        await employees.CreateWithScheduleAsync(employee, schedule, days);

        var clock = new FakeClock(new DateOnly(2026, 12, 14));
        var service = new RequestService(employees, users, schedules, ledger, clock, rules: rules);

        var submitted = await service.SubmitAsync(employee.Id, owner.Id,
            new SubmitRequestDto(HolidayAccount.Weeks1To5, new DateOnly(2026, 12, 15), new DateOnly(2026, 12, 18), "History snapshot"));
        var approved = await service.ApproveAsync(submitted.Id, owner.Id, "Approve");
        var ledgerBefore = await service.GetLedgerAsync(employee.Id);

        // Future-dated rule change (would be disruptive if applied retroactively).
        var active = (await rules.GetRuleSetsAsync()).First(r => r.IsActive);
        var futureEffective = new DateOnly(2028, 1, 1);
        await rules.AddParameterAsync(active.Id, new AddRuleParameterRequest(RuleParameterKeys.MaxDebtDays, "0", futureEffective));

        var requestAfter = (await service.GetRequestsAsync(employee.Id)).Single(r => r.Id == approved.Id);
        var ledgerAfter = await service.GetLedgerAsync(employee.Id);

        Assert.Equal(approved.CostHours, requestAfter.CostHours);
        Assert.Equal(approved.Status, requestAfter.Status);
        Assert.Equal(ledgerBefore.Count, ledgerAfter.Count);
        Assert.Equal(ledgerBefore.Sum(e => e.Hours), ledgerAfter.Sum(e => e.Hours));

        // Future evaluation uses future rule (max debt 0 means no debt allowed when shortfall exists) - history remains unchanged.
        var futureService = new RequestService(employees, users, schedules, ledger, new FakeClock(futureEffective.AddDays(1)), rules: rules);
        var futureRequests = await futureService.GetRequestsAsync(employee.Id);
        Assert.Contains(futureRequests, r => r.Id == approved.Id && r.CostHours == approved.CostHours);
    }

    private sealed class FakeClock : IClock
    {
        public FakeClock(DateOnly today) { Today = today; }
        public DateOnly Today { get; }
    }
}
