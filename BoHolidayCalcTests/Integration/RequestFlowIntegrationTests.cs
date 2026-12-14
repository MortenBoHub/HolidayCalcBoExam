using BoHolidayCalcRepo.repo.Entities;
using BoHolidayCalcRepo.repo.Repositories;
using BoHolidayCalcService.service.Engine;
using BoHolidayCalcService.service.Requests;
using Xunit;

namespace BoHolidayCalcTests.Integration;

[Trait("Category", "Integration")]
public sealed class RequestFlowIntegrationTests
{
    [Fact]
    public async Task SubmitReservesHoursAndApprovalKeepsBalance()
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
            new FakeClock(new DateOnly(2026, 12, 14)));

        var department = await departments.GetByNameAsync("Erhverv")
                         ?? throw new InvalidOperationException("Seed department 'Erhverv' is missing.");
        var owner = await users.GetByEmailAsync("owner@businessesbjerg.com")
                    ?? throw new InvalidOperationException("Seed owner user is missing.");

        var suffix = Guid.NewGuid().ToString("N")[..8];
        var employee = new EmployeeEntity
        {
            Id = Guid.NewGuid(),
            FirstName = "Integration",
            LastName = suffix,
            OrgEmail = $"integration{suffix}@businessesbjerg.com",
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
                EndTime = TimeSpan.FromHours(16)
            })
            .ToArray();

        await employees.CreateWithScheduleAsync(employee, schedule, days);

        var before = await service.GetBalanceAsync(employee.Id);
        var preview = await service.PreviewAsync(
            employee.Id,
            new PreviewRequestDto(HolidayAccount.Weeks1To5, new DateOnly(2026, 12, 15), new DateOnly(2026, 12, 18)));

        Assert.Empty(preview.Violations);
        Assert.Equal(32m, preview.CostHours);

        var submitted = await service.SubmitAsync(
            employee.Id,
            owner.Id,
            new SubmitRequestDto(
                HolidayAccount.Weeks1To5,
                new DateOnly(2026, 12, 15),
                new DateOnly(2026, 12, 18),
                "Integration test"));

        Assert.Equal("Pending", submitted.Status);

        var afterSubmit = await service.GetBalanceAsync(employee.Id);
        Assert.Equal(32m, before.Hours - afterSubmit.Hours);

        var approved = await service.ApproveAsync(submitted.Id, owner.Id, "Approved in integration test");
        Assert.Equal("Approved", approved.Status);

        var afterApproval = await service.GetBalanceAsync(employee.Id);
        Assert.Equal(afterSubmit.Hours, afterApproval.Hours);

        var rejectedRequest = await service.SubmitAsync(
            employee.Id,
            owner.Id,
            new SubmitRequestDto(
                HolidayAccount.Weeks1To5,
                new DateOnly(2026, 12, 21),
                new DateOnly(2026, 12, 22),
                "Reject test"));

        var afterSecondSubmit = await service.GetBalanceAsync(employee.Id);
        Assert.Equal(16m, afterApproval.Hours - afterSecondSubmit.Hours);

        var rejected = await service.RejectAsync(rejectedRequest.Id, owner.Id, "Rejected in integration test");
        Assert.Equal("Rejected", rejected.Status);

        var afterReject = await service.GetBalanceAsync(employee.Id);
        Assert.Equal(afterApproval.Hours, afterReject.Hours);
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
