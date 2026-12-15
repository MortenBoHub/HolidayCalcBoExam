using BoHolidayCalcRepo.repo.Entities;
using BoHolidayCalcRepo.repo.Repositories;
using BoHolidayCalcService.service.Common;
using BoHolidayCalcService.service.Requests;

namespace BoHolidayCalcService.service.Org;

public interface IOrgService
{
    Task<List<DepartmentDto>> GetDepartmentsAsync(CancellationToken ct = default);
    Task<DepartmentDto> CreateDepartmentAsync(CreateDepartmentRequest request, CancellationToken ct = default);
    Task<List<EmployeeDto>> GetEmployeesAsync(CancellationToken ct = default);
    Task<EmployeeDto?> GetEmployeeAsync(Guid id, CancellationToken ct = default);
    Task<EmployeeDto> CreateEmployeeAsync(CreateEmployeeRequest request, Guid? createdBy, CancellationToken ct = default);
    Task<EmployeeDto> UpdateEmployeeAsync(Guid id, UpdateEmployeeRequest request, CancellationToken ct = default);
    Task<List<WorkScheduleDto>> GetSchedulesAsync(Guid employeeId, CancellationToken ct = default);
    Task<WorkScheduleDto> CreateScheduleAsync(Guid employeeId, WorkScheduleInput request, Guid? createdBy, CancellationToken ct = default);
    Task SeedAsync(CancellationToken ct = default);
}

public sealed class OrgService : IOrgService
{
    private static readonly string[] SeedDepartmentNames =
    [
        "Ledelse", "Økonomi", "Erhverv", "Marketing", "Projekter", "Sekretariat"
    ];

    private readonly IDepartmentRepository _departments;
    private readonly IEmployeeRepository _employees;
    private readonly IWorkScheduleRepository _schedules;
    private readonly IUserRepository _users;
    private readonly IRequestService _requests;
    private readonly string _orgEmailDomain;

    public OrgService(
        IDepartmentRepository departments,
        IEmployeeRepository employees,
        IWorkScheduleRepository schedules,
        IUserRepository users,
        IRequestService requests,
        string? orgEmailDomain)
    {
        _departments = departments;
        _employees = employees;
        _schedules = schedules;
        _users = users;
        _requests = requests;
        _orgEmailDomain = orgEmailDomain ?? "businessesbjerg.com";
    }

    public async Task<List<DepartmentDto>> GetDepartmentsAsync(CancellationToken ct = default)
    {
        var departments = await _departments.GetAllAsync(ct);
        return departments.Select(ToDto).ToList();
    }

    public async Task<DepartmentDto> CreateDepartmentAsync(CreateDepartmentRequest request, CancellationToken ct = default)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        if (name.Length == 0)
        {
            throw new AppErrorException(400, "Department name is required.");
        }

        if (await _departments.GetByNameAsync(name, ct) is not null)
        {
            throw new AppErrorException(409, $"Department '{name}' already exists.");
        }

        var department = new DepartmentEntity { Id = Guid.NewGuid(), Name = name, IsActive = true };
        await _departments.InsertAsync(department, ct);
        return ToDto(department);
    }

    public async Task<List<EmployeeDto>> GetEmployeesAsync(CancellationToken ct = default)
    {
        var employees = await _employees.GetAllAsync(ct);
        return employees.Select(ToDto).ToList();
    }

    public async Task<EmployeeDto?> GetEmployeeAsync(Guid id, CancellationToken ct = default)
    {
        var employee = await _employees.GetByIdAsync(id, ct);
        return employee is null ? null : ToDto(employee);
    }

    public async Task<EmployeeDto> CreateEmployeeAsync(
        CreateEmployeeRequest request,
        Guid? createdBy,
        CancellationToken ct = default)
    {
        var orgEmail = NormalizeEmail(request.OrgEmail);
        if (!IsOrgEmail(orgEmail))
        {
            throw new AppErrorException(400, $"Org email must end with @{_orgEmailDomain}.");
        }

        if (await _employees.GetByOrgEmailAsync(orgEmail, ct) is not null)
        {
            throw new AppErrorException(409, $"Employee with email '{orgEmail}' already exists.");
        }

        await ValidateDepartmentAsync(request.DepartmentId, ct);
        ValidateEmployment(request.EmploymentType, request.EmploymentStart, request.EmploymentEnd);

        var (schedule, days) = BuildSchedule(request.Schedule, createdBy);

        var employee = new EmployeeEntity
        {
            Id = Guid.NewGuid(),
            FirstName = (request.FirstName ?? string.Empty).Trim(),
            LastName = (request.LastName ?? string.Empty).Trim(),
            OrgEmail = orgEmail,
            DepartmentId = request.DepartmentId,
            EmploymentType = request.EmploymentType,
            EmploymentStart = request.EmploymentStart,
            EmploymentEnd = request.EmploymentEnd,
            IsActive = true
        };

        if (employee.FirstName.Length == 0 || employee.LastName.Length == 0)
        {
            throw new AppErrorException(400, "First name and last name are required.");
        }

        await _employees.CreateWithScheduleAsync(employee, schedule, days, ct);
        return ToDto(employee);
    }

    public async Task<EmployeeDto> UpdateEmployeeAsync(Guid id, UpdateEmployeeRequest request, CancellationToken ct = default)
    {
        var employee = await _employees.GetByIdAsync(id, ct);
        if (employee is null)
        {
            throw new AppErrorException(404, $"Employee {id} not found.");
        }

        await ValidateDepartmentAsync(request.DepartmentId, ct);
        ValidateEmployment(request.EmploymentType, request.EmploymentStart, request.EmploymentEnd);

        employee.FirstName = (request.FirstName ?? string.Empty).Trim();
        employee.LastName = (request.LastName ?? string.Empty).Trim();
        employee.DepartmentId = request.DepartmentId;
        employee.EmploymentType = request.EmploymentType;
        employee.EmploymentStart = request.EmploymentStart;
        employee.EmploymentEnd = request.EmploymentEnd;
        employee.IsActive = request.IsActive;

        if (employee.FirstName.Length == 0 || employee.LastName.Length == 0)
        {
            throw new AppErrorException(400, "First name and last name are required.");
        }

        await _employees.UpdateAsync(employee, ct);
        return ToDto(employee);
    }

    public async Task<List<WorkScheduleDto>> GetSchedulesAsync(Guid employeeId, CancellationToken ct = default)
    {
        var schedules = await _schedules.GetByEmployeeAsync(employeeId, ct);
        var result = new List<WorkScheduleDto>(schedules.Count);

        foreach (var schedule in schedules)
        {
            var days = await _schedules.GetDaysAsync(schedule.Id, ct);
            result.Add(ToDto(schedule, days));
        }

        return result;
    }

    public async Task<WorkScheduleDto> CreateScheduleAsync(
        Guid employeeId,
        WorkScheduleInput request,
        Guid? createdBy,
        CancellationToken ct = default)
    {
        if (await _employees.GetByIdAsync(employeeId, ct) is null)
        {
            throw new AppErrorException(404, $"Employee {employeeId} not found.");
        }

        var (schedule, days) = BuildSchedule(request, createdBy);
        schedule.EmployeeId = employeeId;

        var upperBound = schedule.EffectiveTo ?? new DateOnly(9999, 12, 31);
        var overlappingFuture = (await _schedules.GetByEmployeeAsync(employeeId, ct))
            .Any(s => s.EffectiveFrom >= schedule.EffectiveFrom
                      && s.EffectiveFrom < upperBound
                      && (s.EffectiveTo is null || schedule.EffectiveFrom <= s.EffectiveTo));
        if (overlappingFuture)
        {
            throw new AppErrorException(409, "Schedule overlaps a later schedule for this employee.");
        }

        await _schedules.CloseFromAsync(employeeId, schedule.EffectiveFrom, ct);
        await _schedules.InsertWithDaysAsync(schedule, days, ct);
        await _requests.ConvertScheduleAsync(employeeId, request, createdBy, ct);
        return ToDto(schedule, days);
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        foreach (var name in SeedDepartmentNames)
        {
            if (await _departments.GetByNameAsync(name, ct) is null)
            {
                await _departments.InsertAsync(
                    new DepartmentEntity { Id = Guid.NewGuid(), Name = name, IsActive = true },
                    ct);
            }
        }

        var seedEmployees = new (string Email, string FirstName, string LastName, string Department)[]
        {
            ($"owner@{_orgEmailDomain}", "System", "Owner", "Ledelse"),
            ($"accountant@{_orgEmailDomain}", "Accountant", "Accountant", "Økonomi"),
            ($"employee@{_orgEmailDomain}", "Employee", "Employee", "Erhverv"),
            ($"employee2@{_orgEmailDomain}", "Anna", "Jensen", "Marketing"),
            ($"employee3@{_orgEmailDomain}", "Mikkel", "Nielsen", "Projekter")
        };

        foreach (var (email, firstName, lastName, departmentName) in seedEmployees)
        {
            var department = await _departments.GetByNameAsync(departmentName, ct)
                             ?? throw new AppErrorException(500, $"Seed department '{departmentName}' is missing.");

            var employee = await _employees.GetByOrgEmailAsync(email, ct);
            if (employee is null)
            {
                employee = new EmployeeEntity
                {
                    Id = Guid.NewGuid(),
                    FirstName = firstName,
                    LastName = lastName,
                    OrgEmail = email,
                    DepartmentId = department.Id,
                    EmploymentType = EmploymentTypes.FullTime,
                    EmploymentStart = new DateOnly(2026, 1, 1),
                    EmploymentEnd = null,
                    IsActive = true
                };

                var (schedule, days) = BuildSchedule(DefaultSchedule(), null);
                await _employees.CreateWithScheduleAsync(employee, schedule, days, ct);
            }
            else
            {
                var existingSchedules = await _schedules.GetByEmployeeAsync(employee.Id, ct);
                if (existingSchedules.Count == 0)
                {
                    var (schedule, days) = BuildSchedule(DefaultSchedule(), null);
                    schedule.EmployeeId = employee.Id;
                    await _schedules.InsertWithDaysAsync(schedule, days, ct);
                }
            }
        }

        var users = await _users.GetAllAsync(ct);
        foreach (var user in users)
        {
            if (user.EmployeeId is not null)
            {
                continue;
            }

            var employee = await _employees.GetByOrgEmailAsync(user.Email, ct);
            if (employee is not null)
            {
                user.EmployeeId = employee.Id;
                await _users.UpdateAsync(user, ct);
            }
        }
    }

    private async Task ValidateDepartmentAsync(Guid departmentId, CancellationToken ct)
    {
        var department = await _departments.GetByIdAsync(departmentId, ct);
        if (department is null || !department.IsActive)
        {
            throw new AppErrorException(400, "Department does not exist or is inactive.");
        }
    }

    private static void ValidateEmployment(string employmentType, DateOnly start, DateOnly? end)
    {
        if (employmentType != EmploymentTypes.FullTime && employmentType != EmploymentTypes.PartTime)
        {
            throw new AppErrorException(400, "Employment type must be FullTime or PartTime.");
        }

        if (end is not null && end <= start)
        {
            throw new AppErrorException(400, "Employment end must be after employment start.");
        }
    }

    private static (WorkScheduleEntity Schedule, List<WorkScheduleDayEntity> Days) BuildSchedule(
        WorkScheduleInput request,
        Guid? createdBy)
    {
        if (request.EffectiveTo is not null && request.EffectiveTo <= request.EffectiveFrom)
        {
            throw new AppErrorException(400, "Schedule effective end must be after effective from.");
        }

        var dayInputs = request.Days ?? [];
        var weekdays = dayInputs.Select(d => d.Weekday).ToList();
        if (weekdays.Count != 5 || weekdays.Distinct().Count() != 5 || weekdays.Any(w => w is < 1 or > 5))
        {
            throw new AppErrorException(400, "Schedule must contain exactly one entry for each weekday 1-5 (Mon-Fri).");
        }

        var days = dayInputs
            .Select(d =>
            {
                if (d.EndTime <= d.StartTime)
                {
                    throw new AppErrorException(400, "Schedule end time must be after start time.");
                }

                return new WorkScheduleDayEntity
                {
                    Id = Guid.NewGuid(),
                    Weekday = (short)d.Weekday,
                    StartTime = d.StartTime,
                    EndTime = d.EndTime
                };
            })
            .ToList();

        var schedule = new WorkScheduleEntity
        {
            Id = Guid.NewGuid(),
            EffectiveFrom = request.EffectiveFrom,
            EffectiveTo = request.EffectiveTo,
            Label = string.IsNullOrWhiteSpace(request.Label) ? "Standard" : request.Label.Trim(),
            CreatedBy = createdBy
        };

        return (schedule, days);
    }

    private string NormalizeEmail(string? email) => (email ?? string.Empty).Trim().ToLowerInvariant();

    private bool IsOrgEmail(string email) =>
        email.EndsWith($"@{_orgEmailDomain}", StringComparison.OrdinalIgnoreCase)
        && email.Count(c => c == '@') == 1;

    private static WorkScheduleInput DefaultSchedule() =>
        new(
            new DateOnly(2026, 1, 1),
            null,
            "Standard",
            Enumerable.Range(1, 5)
                .Select(d => new WorkScheduleDayDto(d, TimeSpan.FromHours(8), TimeSpan.FromHours(16)))
                .ToArray());

    private static DepartmentDto ToDto(DepartmentEntity d) => new(d.Id, d.Name, d.IsActive);

    private static EmployeeDto ToDto(EmployeeEntity e) =>
        new(
            e.Id,
            e.FirstName,
            e.LastName,
            e.OrgEmail,
            e.DepartmentId,
            e.EmploymentType,
            e.EmploymentStart,
            e.EmploymentEnd,
            e.IsActive);

    private static WorkScheduleDto ToDto(WorkScheduleEntity s, IReadOnlyList<WorkScheduleDayEntity> days) =>
        new(
            s.Id,
            s.EmployeeId,
            s.EffectiveFrom,
            s.EffectiveTo,
            s.Label,
            days.Select(d => new WorkScheduleDayDto(d.Weekday, d.StartTime, d.EndTime)).ToArray());
}
