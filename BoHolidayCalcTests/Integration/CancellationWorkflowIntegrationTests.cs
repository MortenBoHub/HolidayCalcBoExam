using BoHolidayCalcRepo.repo.Entities;
using BoHolidayCalcRepo.repo.Repositories;
using BoHolidayCalcService.service.Common;
using BoHolidayCalcService.service.Engine;
using BoHolidayCalcService.service.Requests;
using Xunit;

namespace BoHolidayCalcTests.Integration;

[Trait("Category", "Integration")]
public sealed class CancellationWorkflowIntegrationTests
{
    private const string DefaultConnectionString =
        "Host=localhost;Port=5433;Database=boholidaycalc;Username=boholidaycalc;Password=boholidaycalc";

    [Fact]
    public async Task ApprovedCancellationReturnsHoursAndRecordsCancellationEntry()
    {
        var (service, ledger, employee, ownerId) = await CreateFixtureAsync(new DateOnly(2026, 12, 14));
        var before = (await service.GetBalanceAsync(employee.Id)).Hours;

        var request = await CreateApprovedRequestAsync(
            service,
            employee.Id,
            ownerId,
            new DateOnly(2026, 12, 28),
            new DateOnly(2026, 12, 29));

        var afterApproval = (await service.GetBalanceAsync(employee.Id)).Hours;
        Assert.Equal(before - 16m, afterApproval);

        var pending = await service.RequestCancellationAsync(request.Id, employee.Id, "Familiesygdom");
        Assert.Equal(RequestStatuses.CancellationPending, pending.Status);
        Assert.Equal("Familiesygdom", pending.CancellationReason);
        Assert.NotNull(pending.CancellationRequestedAt);
        Assert.Equal(afterApproval, (await service.GetBalanceAsync(employee.Id)).Hours);

        var cancelled = await service.DecideCancellationAsync(request.Id, ownerId, true, "Annullering godkendt");
        Assert.Equal(RequestStatuses.Cancelled, cancelled.Status);
        Assert.NotNull(cancelled.CancelledAt);
        Assert.Equal(before, (await service.GetBalanceAsync(employee.Id)).Hours, 4);

        var cancellationEntries = (await ledger.GetLedgerByRequestAsync(request.Id))
            .Where(e => e.EntryType == LedgerEntryTypes.Cancellation)
            .ToList();
        Assert.NotEmpty(cancellationEntries);
        Assert.All(cancellationEntries, e => Assert.True(e.Hours > 0));
        Assert.Equal(16m, cancellationEntries.Sum(e => e.Hours));

        var secondAttempt = await Assert.ThrowsAsync<AppErrorException>(
            () => service.RequestCancellationAsync(request.Id, employee.Id, "Ny begrundelse"));
        Assert.Equal(409, secondAttempt.StatusCode);
    }

    [Fact]
    public async Task DeniedCancellationRestoresApprovedStatusAndKeepsBalance()
    {
        var (service, ledger, employee, ownerId) = await CreateFixtureAsync(new DateOnly(2026, 12, 14));
        var before = (await service.GetBalanceAsync(employee.Id)).Hours;

        var request = await CreateApprovedRequestAsync(
            service,
            employee.Id,
            ownerId,
            new DateOnly(2027, 1, 4),
            new DateOnly(2027, 1, 5));

        var afterApproval = (await service.GetBalanceAsync(employee.Id)).Hours;
        Assert.Equal(before - 16m, afterApproval);

        await service.RequestCancellationAsync(request.Id, employee.Id, "Skal afvikles alligevel");

        var denied = await service.DecideCancellationAsync(request.Id, ownerId, false, "Annullering afvist");
        Assert.Equal(RequestStatuses.Approved, denied.Status);
        Assert.Equal("Annullering afvist", denied.CancellationDecisionNote);
        Assert.Null(denied.CancelledAt);
        Assert.Equal(afterApproval, (await service.GetBalanceAsync(employee.Id)).Hours);

        Assert.DoesNotContain(
            (await ledger.GetLedgerByRequestAsync(request.Id)),
            e => e.EntryType == LedgerEntryTypes.Cancellation);
    }

    [Fact]
    public async Task CancellationRejectsStartedHolidayAndForeignEmployee()
    {
        var (service, _, employee, ownerId) = await CreateFixtureAsync(new DateOnly(2026, 12, 28));
        var otherEmployee = await CreateEmployeeAsync("Anden", Guid.NewGuid().ToString("N")[..8]);

        var request = await CreateApprovedRequestAsync(
            service,
            employee.Id,
            ownerId,
            new DateOnly(2026, 12, 28),
            new DateOnly(2026, 12, 29));

        var started = await Assert.ThrowsAsync<AppErrorException>(
            () => service.RequestCancellationAsync(request.Id, employee.Id, "Alligevel syg"));
        Assert.Equal(409, started.StatusCode);

        var futureRequest = await CreateApprovedRequestAsync(
            service,
            employee.Id,
            ownerId,
            new DateOnly(2027, 1, 4),
            new DateOnly(2027, 1, 5));

        var foreign = await Assert.ThrowsAsync<AppErrorException>(
            () => service.RequestCancellationAsync(futureRequest.Id, otherEmployee.Id, "Ikke min ferie"));
        Assert.Equal(403, foreign.StatusCode);
    }

    private static async Task<HolidayRequestDto> CreateApprovedRequestAsync(
        RequestService service,
        Guid employeeId,
        Guid ownerId,
        DateOnly from,
        DateOnly to)
    {
        var submitted = await service.SubmitAsync(
            employeeId,
            ownerId,
            new SubmitRequestDto(HolidayAccount.Weeks1To5, from, to, "Integration test"),
            default);
        return await service.ApproveAsync(submitted.Id, ownerId, "Approved in integration test", default);
    }

    private static async Task<(RequestService Service, HolidayLedgerRepository Ledger, EmployeeEntity Employee, Guid OwnerId)>
        CreateFixtureAsync(DateOnly today)
    {
        var connectionString = Environment.GetEnvironmentVariable("HOLIDAYCALC_DB") ?? DefaultConnectionString;

        var departments = new DepartmentRepository(connectionString);
        var employees = new EmployeeRepository(connectionString);
        var users = new UserRepository(connectionString);
        var schedules = new WorkScheduleRepository(connectionString);
        var ledger = new HolidayLedgerRepository(connectionString);
        var service = new RequestService(employees, users, schedules, ledger, new FakeClock(today));

        var employee = await CreateEmployeeAsync("Kansellation", Guid.NewGuid().ToString("N")[..8]);
        var owner = await users.GetByEmailAsync("owner@businessesbjerg.com")
                    ?? throw new InvalidOperationException("Seed owner user is missing.");

        return (service, ledger, employee, owner.Id);
    }

    private static async Task<EmployeeEntity> CreateEmployeeAsync(string firstName, string suffix)
    {
        var connectionString = Environment.GetEnvironmentVariable("HOLIDAYCALC_DB") ?? DefaultConnectionString;
        var departments = new DepartmentRepository(connectionString);
        var employees = new EmployeeRepository(connectionString);

        var department = await departments.GetByNameAsync("Erhverv")
                         ?? throw new InvalidOperationException("Seed department 'Erhverv' is missing.");

        var employee = new EmployeeEntity
        {
            Id = Guid.NewGuid(),
            FirstName = firstName,
            LastName = suffix,
            OrgEmail = $"cancellation{suffix}@businessesbjerg.com",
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
        return employee;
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
