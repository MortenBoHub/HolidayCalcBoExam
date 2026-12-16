using BoHolidayCalcRepo.repo.Entities;
using BoHolidayCalcRepo.repo.Repositories;
using BoHolidayCalcService.service.Engine;
using BoHolidayCalcService.service.Requests;
using Xunit;

namespace BoHolidayCalcTests.Integration;

[Trait("Category", "Integration")]
public sealed class ProjectionServiceIntegrationTests
{
    [Fact]
    public async Task GetProjection_ReturnsFutureBalanceAndMaxDays()
    {
        var connectionString = Environment.GetEnvironmentVariable("HOLIDAYCALC_DB")
                               ?? "Host=localhost;Port=5433;Database=boholidaycalc;Username=boholidaycalc;Password=boholidaycalc";

        var departments = new DepartmentRepository(connectionString);
        var employees = new EmployeeRepository(connectionString);
        var users = new UserRepository(connectionString);
        var schedules = new WorkScheduleRepository(connectionString);
        var ledger = new HolidayLedgerRepository(connectionString);
        var service = new RequestService(
            employees,
            users,
            schedules,
            ledger,
            new FakeClock(new DateOnly(2026, 1, 15)));

        var department = await departments.GetByNameAsync("Erhverv")
                         ?? throw new InvalidOperationException("Seed department 'Erhverv' is missing.");

        var suffix = Guid.NewGuid().ToString("N")[..8];
        var employee = new EmployeeEntity
        {
            Id = Guid.NewGuid(),
            FirstName = "Projection",
            LastName = suffix,
            OrgEmail = $"projection{suffix}@businessesbjerg.com",
            DepartmentId = department.Id,
            EmploymentType = EmploymentTypes.FullTime,
            EmploymentStart = new DateOnly(2026, 1, 1),
            EmploymentEnd = null,
            IsActive = true
        };

        var schedule = new WorkScheduleEntity
        {
            Id = Guid.NewGuid(),
            EffectiveFrom = new DateOnly(2026, 1, 1),
            EffectiveTo = null,
            Label = "Standard"
        };
        var days = Enumerable.Range(1, 5)
            .Select(d => new WorkScheduleDayEntity
            {
                Id = Guid.NewGuid(),
                Weekday = (short)d,
                StartTime = TimeSpan.FromHours(8),
                EndTime = new TimeSpan(15, 24, 0) // 7.4 hours
            })
            .ToArray();

        await employees.CreateWithScheduleAsync(employee, schedule, days);

        // As of 2026-08-01 (before 2026-08-31 expiry of holiday year 2025 lots),
        // employee should have accrued Jan-Aug (8 months) for Weeks1To5 = 123.3332h
        // (last month of holiday year has rounding adjustment).
        var projection = await service.GetProjectionAsync(employee.Id, new DateOnly(2026, 8, 1));

        var weeks1To5 = projection.Accounts.Single(a => a.Account == HolidayAccount.Weeks1To5);
        Assert.Equal(123.3332m, weeks1To5.ProjectedHours);
        Assert.True(weeks1To5.MaxConsecutiveWorkingDays > 0);
        Assert.True(weeks1To5.DayEquivalent > 0);

        var week6 = projection.Accounts.Single(a => a.Account == HolidayAccount.Week6);
        Assert.True(week6.ProjectedHours >= 0);
    }

    private sealed class FakeClock : IClock
    {
        public FakeClock(DateOnly today)
        {
            Today = today;
        }

        public DateOnly Today { get; }
    }
}
