using BoHolidayCalcRepo.repo.Entities;
using BoHolidayCalcRepo.repo.Repositories;
using BoHolidayCalcService.service.Engine;
using BoHolidayCalcService.service.Obstacles;
using BoHolidayCalcService.service.Requests;
using Xunit;

namespace BoHolidayCalcTests.Integration;

[Trait("Category", "Integration")]
public sealed class ObstacleIntegrationTests
{
    private static string Conn() => Environment.GetEnvironmentVariable("HOLIDAYCALC_DB")
        ?? "Host=localhost;Port=5433;Database=boholidaycalc;Username=boholidaycalc;Password=boholidaycalc";

    [Fact]
    public async Task Obstacle_ReturnHours_And_Replacement_AreAudited()
    {
        var cs = Conn();
        var departments = new DepartmentRepository(cs);
        var employees = new EmployeeRepository(cs);
        var users = new UserRepository(cs);
        var schedules = new WorkScheduleRepository(cs);
        var ledger = new HolidayLedgerRepository(cs);
        var obstaclesRepo = new ObstacleRepository(cs);
        var clock = new FakeClock(new DateOnly(2026, 7, 1));
        var requests = new RequestService(employees, users, schedules, ledger, clock);
        var service = new ObstacleService(obstaclesRepo, employees, ledger, clock);

        var dept = await departments.GetByNameAsync("Erhverv") ?? throw new InvalidOperationException("missing dept");
        var owner = await users.GetByEmailAsync("owner@businessesbjerg.com") ?? throw new InvalidOperationException("missing owner");
        var suffix = Guid.NewGuid().ToString("N")[..8];
        var employee = new EmployeeEntity { Id = Guid.NewGuid(), FirstName = "Obs", LastName = suffix, OrgEmail = $"obs{suffix}@businessesbjerg.com", DepartmentId = dept.Id, EmploymentType = EmploymentTypes.FullTime, EmploymentStart = new DateOnly(2026, 1, 1), EmploymentEnd = null, IsActive = true };
        var schedule = new WorkScheduleEntity { Id = Guid.NewGuid(), EffectiveFrom = new DateOnly(2026, 1, 1), EffectiveTo = null, Label = "Standard" };
        var days = Enumerable.Range(1, 5).Select(d => new WorkScheduleDayEntity { Id = Guid.NewGuid(), Weekday = (short)d, StartTime = TimeSpan.FromHours(8), EndTime = TimeSpan.FromHours(16) }).ToArray();
        await employees.CreateWithScheduleAsync(employee, schedule, days);

        var before = await requests.GetBalanceAsync(employee.Id);
        var created = await service.CreateAsync(new CreateObstacleRequest(employee.Id, null, "Illness", new DateOnly(2026, 7, 2), new DateOnly(2026, 7, 3), true, "Employer", "Flu"), owner.Id);
        var returned = await service.ReturnHoursAsync(created.Id, new ReturnObstacleHoursRequest(8m, HolidayAccount.Weeks1To5, "Manual return"), owner.Id);
        var replaced = await service.RecordReplacementAsync(created.Id, new RecordReplacementRequest(4m, "Replacement recorded"), owner.Id);
        var detail = await service.GetByIdAsync(created.Id);
        var after = await requests.GetBalanceAsync(employee.Id);

        Assert.Equal(8m, returned.ReturnedHours);
        Assert.Equal(4m, replaced.ReplacementHours);
        Assert.Contains(detail.Audit, a => a.Action == "Created");
        Assert.Contains(detail.Audit, a => a.Action == "ReturnedHours");
        Assert.Contains(detail.Audit, a => a.Action == "RecordedReplacement");
        Assert.Equal(before.Hours + 8m, after.Hours);
    }

    private sealed class FakeClock : IClock { public FakeClock(DateOnly today) { Today = today; } public DateOnly Today { get; } }
}
