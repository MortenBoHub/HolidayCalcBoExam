using BoHolidayCalcRepo.repo.Entities;
using BoHolidayCalcRepo.repo.Repositories;
using BoHolidayCalcService.service.Common;
using BoHolidayCalcService.service.Engine;
using BoHolidayCalcService.service.Org;
using BoHolidayCalcService.service.Requests;
using Xunit;

namespace BoHolidayCalcTests.Integration;

[Trait("Category", "Integration")]
public sealed class ScheduleChangeConversionIntegrationTests
{
    private const string DefaultConnectionString =
        "Host=localhost;Port=5433;Database=boholidaycalc;Username=boholidaycalc;Password=boholidaycalc;Include Error Detail=true";

    [Fact]
    public async Task ScheduleChange_PreservesDaysAndRecostsFutureApprovedHoliday()
    {
        var (org, requests, ledger, employee, ownerId) = await CreateFixtureAsync(new DateOnly(2026, 12, 15));
        var balanceBefore = (await requests.GetBalanceAsync(employee.Id)).Hours;

        var submitted = await requests.SubmitAsync(
            employee.Id,
            ownerId,
            new SubmitRequestDto(
                HolidayAccount.Weeks1To5,
                new DateOnly(2027, 4, 5),
                new DateOnly(2027, 4, 9),
                null),
            default);
        await requests.ApproveAsync(submitted.Id, ownerId, "Approved in integration test", default);

        var balanceAfterBooking = (await requests.GetBalanceAsync(employee.Id)).Hours;
        var conversion = await org.CreateScheduleAsync(
            employee.Id,
            new WorkScheduleInput(
                new DateOnly(2027, 1, 1),
                null,
                "Reduced hours",
                Enumerable.Range(1, 5)
                    .Select(d => new WorkScheduleDayDto(
                        d,
                        TimeSpan.FromHours(8),
                        TimeSpan.FromHours(14)))
                    .ToArray()),
            ownerId,
            default);

        var balanceAfterConversion = (await requests.GetBalanceAsync(employee.Id)).Hours;
        var convertedRequest = (await requests.GetRequestsAsync(employee.Id)).Single(r => r.Id == submitted.Id);
        var ledgerEntries = await ledger.GetLedgerByEmployeeAsync(employee.Id, default);

        Assert.Equal(5, conversion.Days.Count);
        Assert.Equal(30m, convertedRequest.CostHours, 4);
        Assert.Equal(
            EngineMath.Round4(balanceAfterBooking * 6m / 8m),
            EngineMath.Round4(balanceAfterConversion),
            4);
        Assert.True(balanceAfterConversion < balanceAfterBooking);
        Assert.True(balanceBefore > balanceAfterBooking);
        Assert.Contains(
            ledgerEntries,
            e => e.EntryType == LedgerEntryTypes.ScheduleChangeAdjustment
                 && e.Note is not null
                 && e.Note.Contains("8 h/day")
                 && e.Note.Contains("6 h/day"));
    }

    [Fact]
    public async Task ScheduleChange_RecostsRequestSpanningBoundary()
    {
        var (org, requests, _, employee, ownerId) = await CreateFixtureAsync(new DateOnly(2026, 12, 15));
        var submitted = await requests.SubmitAsync(
            employee.Id,
            ownerId,
            new SubmitRequestDto(
                HolidayAccount.Weeks1To5,
                new DateOnly(2026, 12, 28),
                new DateOnly(2027, 1, 5),
                null),
            default);

        await org.CreateScheduleAsync(
            employee.Id,
            new WorkScheduleInput(
                new DateOnly(2027, 1, 1),
                null,
                "Reduced hours",
                Enumerable.Range(1, 5)
                    .Select(d => new WorkScheduleDayDto(d, TimeSpan.FromHours(8), TimeSpan.FromHours(14)))
                    .ToArray()),
            ownerId,
            default);

        var converted = (await requests.GetRequestsAsync(employee.Id)).Single(r => r.Id == submitted.Id);
        Assert.Equal(50m, converted.CostHours, 4);
    }

    private static async Task<(
        OrgService Org,
        RequestService Requests,
        HolidayLedgerRepository Ledger,
        EmployeeEntity Employee,
        Guid OwnerId)>
        CreateFixtureAsync(DateOnly today)
    {
        var connectionString = Environment.GetEnvironmentVariable("HOLIDAYCALC_DB") ?? DefaultConnectionString;

        var departments = new DepartmentRepository(connectionString);
        var employees = new EmployeeRepository(connectionString);
        var users = new UserRepository(connectionString);
        var schedules = new WorkScheduleRepository(connectionString);
        var ledger = new HolidayLedgerRepository(connectionString);
        var requests = new RequestService(employees, users, schedules, ledger, new FakeClock(today));
        var org = new OrgService(departments, employees, schedules, users, requests, "businessesbjerg.com");

        var employee = await CreateEmployeeAsync("Arbejdsplan", Guid.NewGuid().ToString("N")[..8], connectionString);
        var owner = await users.GetByEmailAsync("owner@businessesbjerg.com")
                    ?? throw new InvalidOperationException("Seed owner user is missing.");

        return (org, requests, ledger, employee, owner.Id);
    }

    private static async Task<EmployeeEntity> CreateEmployeeAsync(
        string firstName,
        string suffix,
        string connectionString)
    {
        var departments = new DepartmentRepository(connectionString);
        var employees = new EmployeeRepository(connectionString);
        var department = await departments.GetByNameAsync("Erhverv")
                         ?? throw new InvalidOperationException("Seed department 'Erhverv' is missing.");

        var employee = new EmployeeEntity
        {
            Id = Guid.NewGuid(),
            FirstName = firstName,
            LastName = suffix,
            OrgEmail = $"schedule{suffix}@businessesbjerg.com",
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
