namespace BoHolidayCalcService.service.Org;

public sealed record DepartmentDto(Guid Id, string Name, bool IsActive);

public sealed record EmployeeDto(
    Guid Id,
    string FirstName,
    string LastName,
    string OrgEmail,
    Guid DepartmentId,
    string EmploymentType,
    DateOnly EmploymentStart,
    DateOnly? EmploymentEnd,
    bool IsActive);

public sealed record WorkScheduleDayDto(int Weekday, TimeSpan StartTime, TimeSpan EndTime);

public sealed record WorkScheduleInput(
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    string Label,
    IReadOnlyList<WorkScheduleDayDto> Days);

public sealed record WorkScheduleDto(
    Guid Id,
    Guid EmployeeId,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    string Label,
    IReadOnlyList<WorkScheduleDayDto> Days);

public sealed record CreateDepartmentRequest(string Name);

public sealed record CreateEmployeeRequest(
    string FirstName,
    string LastName,
    string OrgEmail,
    Guid DepartmentId,
    string EmploymentType,
    DateOnly EmploymentStart,
    DateOnly? EmploymentEnd,
    WorkScheduleInput Schedule);

public sealed record UpdateEmployeeRequest(
    string FirstName,
    string LastName,
    Guid DepartmentId,
    string EmploymentType,
    DateOnly EmploymentStart,
    DateOnly? EmploymentEnd,
    bool IsActive);
