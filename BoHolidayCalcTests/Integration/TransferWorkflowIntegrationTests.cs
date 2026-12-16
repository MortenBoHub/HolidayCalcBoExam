using BoHolidayCalcRepo.repo.Entities;
using BoHolidayCalcRepo.repo.Repositories;
using BoHolidayCalcService.service.Common;
using BoHolidayCalcService.service.Engine;
using BoHolidayCalcService.service.Requests;
using Xunit;

namespace BoHolidayCalcTests.Integration;

[Trait("Category", "Integration")]
public sealed class TransferWorkflowIntegrationTests
{
    [Fact]
    public async Task Transfer_DisabledByDefault_ThenEnabledPathWorks()
    {
        var connectionString = Environment.GetEnvironmentVariable("HOLIDAYCALC_DB")
                               ?? "Host=localhost;Port=5433;Database=boholidaycalc;Username=boholidaycalc;Password=boholidaycalc";

        var departments = new DepartmentRepository(connectionString);
        var employees = new EmployeeRepository(connectionString);
        var users = new UserRepository(connectionString);
        var schedules = new WorkScheduleRepository(connectionString);
        var ledger = new HolidayLedgerRepository(connectionString);
        var clock = new FakeClock(new DateOnly(2026, 2, 1));

        var disabled = new RequestService(employees, users, schedules, ledger, clock, allowTransfer: false);
        var enabled = new RequestService(employees, users, schedules, ledger, clock, allowTransfer: true);

        var department = await departments.GetByNameAsync("Erhverv")
                         ?? throw new InvalidOperationException("Seed department 'Erhverv' is missing.");

        var suffix = Guid.NewGuid().ToString("N")[..8];
        var employee = new EmployeeEntity
        {
            Id = Guid.NewGuid(),
            FirstName = "Transfer",
            LastName = suffix,
            OrgEmail = $"transfer{suffix}@businessesbjerg.com",
            DepartmentId = department.Id,
            EmploymentType = EmploymentTypes.FullTime,
            EmploymentStart = new DateOnly(2026, 1, 1),
            EmploymentEnd = null,
            IsActive = true
        };
        var schedule = new WorkScheduleEntity { Id = Guid.NewGuid(), EffectiveFrom = new DateOnly(2026, 1, 1), EffectiveTo = null, Label = "Standard" };
        var days = Enumerable.Range(1, 5).Select(d => new WorkScheduleDayEntity
        {
            Id = Guid.NewGuid(), Weekday = (short)d, StartTime = TimeSpan.FromHours(8), EndTime = new TimeSpan(15, 24, 0)
        }).ToArray();
        await employees.CreateWithScheduleAsync(employee, schedule, days);

        // Ensure some balance exists (Jan+Feb accrual)
        var balanceBefore = await enabled.GetBalanceAsync(employee.Id);

        var dto = new SubmitTransferDto(HolidayAccount.Weeks1To5, 7.4m, true, "Skriftlig aftale");

        var disabledEx = await Assert.ThrowsAsync<AppErrorException>(() => disabled.SubmitTransferAsync(employee.Id, Guid.NewGuid(), dto));
        Assert.Equal(409, disabledEx.StatusCode);

        var transfer = await enabled.SubmitTransferAsync(employee.Id, Guid.NewGuid(), dto);
        Assert.Equal(RequestStatuses.Pending, transfer.Status);

        // Approve as accountant/system user
        var accountant = await users.GetByEmailAsync("accountant@businessesbjerg.com");
        Assert.NotNull(accountant);

        var approved = await enabled.DecideTransferAsync(transfer.Id, accountant!.Id, true, "Godkendt");
        Assert.Equal(RequestStatuses.Approved, approved.Status);

        var balanceAfter = await enabled.GetBalanceAsync(employee.Id);
        // Total remaining hours across lots should be preserved (moved to target lot)
        var beforeTotal = balanceBefore.Lots.Sum(l => l.RemainingHours);
        var afterTotal = balanceAfter.Lots.Sum(l => l.RemainingHours);
        Assert.Equal(beforeTotal, afterTotal);
    }

    private sealed class FakeClock : IClock
    {
        public FakeClock(DateOnly today) { Today = today; }
        public DateOnly Today { get; }
    }
}
