using BoHolidayCalcRepo.repo.Entities;
using BoHolidayCalcRepo.repo.Repositories;
using BoHolidayCalcService.service.Common;
using BoHolidayCalcService.service.Engine;
using BoHolidayCalcService.service.Org;
using BoHolidayCalcService.service.Rules;
using EngineLot = BoHolidayCalcService.service.Engine.HolidayLot;
using LotEntity = BoHolidayCalcRepo.repo.Entities.HolidayLotEntity;

namespace BoHolidayCalcService.service.Requests;

public interface IRequestService
{
    Task<Guid> GetEmployeeIdForUserAsync(Guid userId, CancellationToken ct = default);
    Task<Guid> GetEmployeeIdForEmailAsync(string email, CancellationToken ct = default);
    Task<RequestPreviewDto> PreviewAsync(Guid employeeId, PreviewRequestDto request, CancellationToken ct = default);
    Task<HolidayRequestDto> SubmitAsync(Guid employeeId, Guid submittedByUserId, SubmitRequestDto request, CancellationToken ct = default);
    Task<HolidayRequestDto> ApproveAsync(Guid requestId, Guid decidedByUserId, string? note, CancellationToken ct = default);
    Task<HolidayRequestDto> RejectAsync(Guid requestId, Guid decidedByUserId, string? note, CancellationToken ct = default);
    Task<HolidayRequestDto> RequestCancellationAsync(Guid requestId, Guid employeeId, string reason, CancellationToken ct = default);
    Task<HolidayRequestDto> DecideCancellationAsync(Guid requestId, Guid decidedByUserId, bool approve, string? note, CancellationToken ct = default);
    Task<List<HolidayRequestDto>> GetRequestsAsync(Guid employeeId, CancellationToken ct = default);
    Task<BalanceDto> GetBalanceAsync(Guid employeeId, CancellationToken ct = default);
    Task<ProjectionDto> GetProjectionAsync(Guid employeeId, DateOnly asOfDate, CancellationToken ct = default);
    Task<List<LedgerEntryDto>> GetLedgerAsync(Guid employeeId, CancellationToken ct = default);
    Task<TransferRequestDto> SubmitTransferAsync(Guid employeeId, Guid submittedByUserId, SubmitTransferDto request, CancellationToken ct = default);
    Task<TransferRequestDto> DecideTransferAsync(Guid transferId, Guid decidedByUserId, bool approve, string? note, CancellationToken ct = default);
    Task<List<TransferRequestDto>> GetTransfersAsync(Guid employeeId, CancellationToken ct = default);
    Task<List<TransferRequestDto>> GetPendingTransfersAsync(CancellationToken ct = default);
    Task<ScheduleConversionDto> ConvertScheduleAsync(
        Guid employeeId,
        WorkScheduleInput newSchedule,
        Guid? decidedBy,
        CancellationToken ct = default);
    Task<ExpiryRunResultDto> ExpireDueLotsAsync(Guid? employeeId, Guid? actorUserId, CancellationToken ct = default);
}

public sealed class RequestService : IRequestService
{
    private const decimal DefaultHoursPerWorkingDay = 7.4m;

    private readonly IEmployeeRepository _employees;
    private readonly IUserRepository _users;
    private readonly IWorkScheduleRepository _schedules;
    private readonly IHolidayLedgerRepository _ledger;
    private readonly IClock _clock;
    private readonly bool _allowTransfer;
    private readonly IRulesService? _rules;

    public RequestService(
        IEmployeeRepository employees,
        IUserRepository users,
        IWorkScheduleRepository schedules,
        IHolidayLedgerRepository ledger,
        IClock clock,
        bool allowTransfer = false,
        IRulesService? rules = null)
    {
        _employees = employees;
        _users = users;
        _schedules = schedules;
        _ledger = ledger;
        _clock = clock;
        _allowTransfer = allowTransfer;
        _rules = rules;
    }

    private async Task<ResolvedRuleParameters> ResolveRulesAsync(DateOnly asOf, CancellationToken ct)
    {
        if (_rules is null)
        {
            return new ResolvedRuleParameters(_allowTransfer, 5, 5, null, "v1");
        }

        var resolved = await _rules.ResolveAsync(asOf, ct);
        // Explicit ctor override wins only when rules service is not present; with rules service, DB is source of truth.
        return resolved;
    }

    public async Task<Guid> GetEmployeeIdForUserAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await _users.GetByIdAsync(userId, ct);
        if (user?.EmployeeId is null)
        {
            throw new AppErrorException(403, "Current user is not linked to an employee.");
        }

        return user.EmployeeId.Value;
    }

    public async Task<Guid> GetEmployeeIdForEmailAsync(string email, CancellationToken ct = default)
    {
        var user = await _users.GetByEmailAsync(email, ct);
        if (user?.EmployeeId is null)
        {
            throw new AppErrorException(403, "Current user is not linked to an employee.");
        }

        return user.EmployeeId.Value;
    }

    public async Task<RequestPreviewDto> PreviewAsync(
        Guid employeeId,
        PreviewRequestDto request,
        CancellationToken ct = default)
    {
        var evaluation = await EvaluateAsync(employeeId, request.Account, request.From, request.To, ct);
        return new RequestPreviewDto(
            evaluation.Cost.TotalHours,
            evaluation.Cost.WorkingDayCount,
            evaluation.WorkingDates,
            evaluation.BalanceBefore,
            evaluation.BalanceAfter,
            evaluation.ProjectedAtAug31,
            evaluation.Violations);
    }

    public async Task<HolidayRequestDto> SubmitAsync(
        Guid employeeId,
        Guid submittedByUserId,
        SubmitRequestDto request,
        CancellationToken ct = default)
    {
        var evaluation = await EvaluateAsync(employeeId, request.Account, request.From, request.To, ct);
        if (evaluation.Violations.Count > 0)
        {
            throw new AppErrorException(400, string.Join(" ", evaluation.Violations));
        }

        var rules = await ResolveRulesAsync(request.From, ct);
        var now = DateTimeOffset.UtcNow;
        var entity = new HolidayRequestEntity
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            Account = AccountCode(request.Account),
            StartDate = request.From,
            EndDate = request.To,
            CostHours = evaluation.Cost.TotalHours,
            Status = RequestStatuses.Pending,
            SubmittedBy = submittedByUserId,
            IsSelfApproval = false,
            RuleSetVersion = rules.RuleSetVersion,
            CreatedAt = now,
            Version = 0
        };

        var entries = new List<LedgerEntryEntity>();
        var updates = new List<LotUpdate>();

        foreach (var allocation in evaluation.Consumption.Allocations)
        {
            var lot = evaluation.AccountLotEntities.Single(l => l.Id == allocation.LotId);
            entries.Add(CreateLedgerEntry(
                employeeId,
                entity.Id,
                allocation.LotId,
                request.Account,
                LedgerEntryTypes.Reservation,
                -allocation.Hours,
                request.From,
                submittedByUserId,
                now));
            updates.Add(new LotUpdate(lot.Id, lot.Version, EngineMath.Round4(lot.RemainingHours - allocation.Hours)));
        }

        if (evaluation.Consumption.UnallocatedHours > 0 && request.Account == HolidayAccount.Weeks1To5)
        {
            var debtTarget = evaluation.AccountLotEntities.FirstOrDefault(l => updates.Any(u => u.LotId == l.Id))
                             ?? evaluation.AccountLotEntities.FirstOrDefault();
            if (debtTarget is not null)
            {
                var existing = updates.FirstOrDefault(u => u.LotId == debtTarget.Id);
                var newRemaining = (existing?.NewRemainingHours ?? debtTarget.RemainingHours)
                                   - evaluation.Consumption.UnallocatedHours;
                if (existing is null)
                {
                    updates.Add(new LotUpdate(debtTarget.Id, debtTarget.Version, EngineMath.Round4(newRemaining)));
                }
                else
                {
                    updates[updates.IndexOf(existing)] = existing with { NewRemainingHours = EngineMath.Round4(newRemaining) };
                }

                entries.Add(CreateLedgerEntry(
                    employeeId,
                    entity.Id,
                    debtTarget.Id,
                    request.Account,
                    LedgerEntryTypes.Reservation,
                    -evaluation.Consumption.UnallocatedHours,
                    request.From,
                    submittedByUserId,
                    now));
            }
        }

        try
        {
            await _ledger.SubmitAsync(entity, entries, updates, ct);
        }
        catch (InvalidOperationException ex)
        {
            throw new AppErrorException(409, ex.Message);
        }

        return ToDto(entity);
    }

    public async Task<HolidayRequestDto> ApproveAsync(
        Guid requestId,
        Guid decidedByUserId,
        string? note,
        CancellationToken ct = default)
    {
        return await DecideAsync(requestId, decidedByUserId, RequestStatuses.Approved, note, ct);
    }

    public async Task<HolidayRequestDto> RejectAsync(
        Guid requestId,
        Guid decidedByUserId,
        string? note,
        CancellationToken ct = default)
    {
        return await DecideAsync(requestId, decidedByUserId, RequestStatuses.Rejected, note, ct);
    }

    public async Task<HolidayRequestDto> RequestCancellationAsync(
        Guid requestId,
        Guid employeeId,
        string reason,
        CancellationToken ct = default)
    {
        var request = await _ledger.GetByIdAsync(requestId, ct)
                      ?? throw new AppErrorException(404, $"Holiday request {requestId} not found.");

        if (request.EmployeeId != employeeId)
        {
            throw new AppErrorException(403, "You can only request cancellation of your own holiday.");
        }

        if (request.Status == RequestStatuses.CancellationPending)
        {
            throw new AppErrorException(409, "A cancellation request is already pending.");
        }

        if (request.Status != RequestStatuses.Approved)
        {
            throw new AppErrorException(409, "Only approved holiday can be cancelled.");
        }

        if (request.StartDate <= _clock.Today)
        {
            throw new AppErrorException(409, "Holiday that has started cannot be cancelled.");
        }

        var trimmedReason = reason?.Trim() ?? string.Empty;
        if (trimmedReason.Length == 0)
        {
            throw new AppErrorException(400, "A cancellation reason is required.");
        }

        var updated = await _ledger.SubmitCancellationAsync(
            requestId,
            request.Version,
            trimmedReason,
            DateTimeOffset.UtcNow,
            ct);

        if (!updated)
        {
            throw new AppErrorException(409, "Holiday request changed while requesting cancellation.");
        }

        return ToDto(await _ledger.GetByIdAsync(requestId, ct)
                     ?? throw new AppErrorException(404, $"Holiday request {requestId} not found."));
    }

    public async Task<HolidayRequestDto> DecideCancellationAsync(
        Guid requestId,
        Guid decidedByUserId,
        bool approve,
        string? note,
        CancellationToken ct = default)
    {
        var request = await _ledger.GetByIdAsync(requestId, ct)
                      ?? throw new AppErrorException(404, $"Holiday request {requestId} not found.");

        if (request.Status != RequestStatuses.CancellationPending)
        {
            throw new AppErrorException(409, "There is no pending cancellation request for this holiday.");
        }

        var decider = await _users.GetByIdAsync(decidedByUserId, ct)
                      ?? throw new AppErrorException(403, "Decision maker not found.");
        var isSelfApproval = decider.EmployeeId == request.EmployeeId;
        var now = DateTimeOffset.UtcNow;

        var entries = new List<LedgerEntryEntity>();
        var lotUpdates = new List<LotUpdate>();

        if (approve)
        {
            var usageByLot = (await _ledger.GetLedgerByRequestAsync(requestId, ct))
                .Where(e => e.EntryType == LedgerEntryTypes.Usage && e.LotId is not null)
                .GroupBy(e => e.LotId!.Value)
                // Usage entries are stored as negative hours; cancellation returns the positive amount.
                .ToDictionary(g => g.Key, g => -g.Sum(e => e.Hours));
            var lots = await _ledger.GetLotsByEmployeeAsync(request.EmployeeId, ct);

            foreach (var (lotId, hours) in usageByLot)
            {
                var lot = lots.FirstOrDefault(l => l.Id == lotId)
                          ?? throw new AppErrorException(409, "Holiday lot for the cancellation is missing.");

                entries.Add(CreateLedgerEntry(
                    request.EmployeeId,
                    requestId,
                    lotId,
                    ParseAccount(request.Account),
                    LedgerEntryTypes.Cancellation,
                    hours,
                    request.StartDate,
                    decidedByUserId,
                    now));
                lotUpdates.Add(new LotUpdate(lotId, lot.Version, EngineMath.Round4(lot.RemainingHours + hours)));
            }
        }

        var newStatus = approve ? RequestStatuses.Cancelled : RequestStatuses.Approved;
        bool updated;
        try
        {
            updated = await _ledger.DecideCancellationAsync(
                requestId,
                request.Version,
                newStatus,
                decidedByUserId,
                isSelfApproval,
                note,
                now,
                approve ? now : null,
                entries,
                lotUpdates,
                ct);
        }
        catch (InvalidOperationException ex)
        {
            throw new AppErrorException(409, ex.Message);
        }

        if (!updated)
        {
            throw new AppErrorException(409, "Cancellation request changed while being decided.");
        }

        return ToDto(await _ledger.GetByIdAsync(requestId, ct)
                     ?? throw new AppErrorException(404, $"Holiday request {requestId} not found."));
    }

    public async Task<List<HolidayRequestDto>> GetRequestsAsync(Guid employeeId, CancellationToken ct = default)
    {
        var requests = await _ledger.GetByEmployeeAsync(employeeId, ct);
        return requests.Select(ToDto).ToList();
    }

    public async Task<BalanceDto> GetBalanceAsync(Guid employeeId, CancellationToken ct = default)
    {
        await EnsureAccrualsThroughAsync(employeeId, _clock.Today, ct);
        var lots = await _ledger.GetLotsByEmployeeAsync(employeeId, ct);
        var todayMonth = new DateOnly(_clock.Today.Year, _clock.Today.Month, 1);
        var currentLots = lots.Where(l => l.EarnedMonth <= todayMonth).ToArray();
        var hours = BalanceEngine.CurrentBalance(currentLots.Select(ToEngineLot));

        return new BalanceDto(
            hours,
            EngineMath.Round2(hours / DefaultHoursPerWorkingDay),
            lots.Select(l => new LotDto(
                l.Id,
                ParseAccount(l.Account),
                l.EarnedMonth,
                l.UsageStart,
                l.ExpiryDate,
                l.InitialHours,
                l.RemainingHours)).ToArray());
    }

    public async Task<ProjectionDto> GetProjectionAsync(Guid employeeId, DateOnly asOfDate, CancellationToken ct = default)
    {
        var employee = await _employees.GetByIdAsync(employeeId, ct)
                       ?? throw new AppErrorException(404, $"Employee {employeeId} not found.");

        var schedules = await GetScheduleRulesAsync(employeeId, ct);
        var results = new List<ProjectionAccountDto>();

        foreach (var account in new[] { HolidayAccount.Weeks1To5, HolidayAccount.Week6 })
        {
            var deadline = account == HolidayAccount.Weeks1To5
                ? new DateOnly(HolidayYearStartYear(asOfDate) + 1, 8, 31)
                : new DateOnly(asOfDate.Year, 12, 31);

            await EnsureAccrualsThroughAsync(employeeId, deadline > asOfDate ? deadline : asOfDate, ct);

            var accountCode = AccountCode(account);
            var lotEntities = (await _ledger.GetLotsByEmployeeAsync(employeeId, ct))
                .Where(l => l.Account == accountCode)
                .ToArray();
            var lots = lotEntities.Select(ToEngineLot).ToArray();
            var todayMonth = new DateOnly(_clock.Today.Year, _clock.Today.Month, 1);
            var asOfMonth = new DateOnly(asOfDate.Year, asOfDate.Month, 1);
            var currentHours = BalanceEngine.CurrentBalance(lots.Where(l => l.EarnedMonth <= todayMonth));

            var futureAccruals = lots
                .Where(l => l.EarnedMonth > todayMonth && l.EarnedMonth <= asOfMonth)
                .Select(l => new AccrualEntry(l.EarnedMonth, l.InitialHours, account));

            var existingRequests = await _ledger.GetByEmployeeAsync(employeeId, ct);
            var futureUsage = existingRequests
                .Where(r => r.Account == accountCode
                            && RequestStatuses.IsActiveBooking(r.Status)
                            && r.StartDate > _clock.Today
                            && r.StartDate <= asOfDate
                            && r.EndDate <= deadline)
                .Select(r => r.CostHours);

            var expiries = lots
                .Where(l => l.ExpiryDate > _clock.Today && l.ExpiryDate <= asOfDate)
                .Select(l => l.RemainingHours);

            var hoursPerDay = GetHoursPerDay(asOfDate, schedules);
            var projected = BalanceEngine.Project(currentHours, futureAccruals, futureUsage, expiries, hoursPerDay);

            var maxDays = await CalculateMaxWorkingDaysAsync(employeeId, account, asOfDate, schedules, ct);
            results.Add(new ProjectionAccountDto(account, asOfDate, projected.CurrentHours, projected.ProjectedHours, projected.DayEquivalent, maxDays));
        }

        return new ProjectionDto(asOfDate, results);
    }

    public async Task<List<LedgerEntryDto>> GetLedgerAsync(Guid employeeId, CancellationToken ct = default)
    {
        var entries = await _ledger.GetLedgerByEmployeeAsync(employeeId, ct);
        return entries.Select(e => new LedgerEntryDto(
            e.Id,
            e.RequestId,
            e.LotId,
            ParseAccount(e.Account),
            e.EntryType,
            e.Hours,
            e.OccurredOn,
            e.CreatedAt,
            e.Note)).ToList();
    }

    private async Task<HolidayRequestDto> DecideAsync(
        Guid requestId,
        Guid decidedByUserId,
        string newStatus,
        string? note,
        CancellationToken ct)
    {
        var request = await _ledger.GetByIdAsync(requestId, ct)
                      ?? throw new AppErrorException(404, $"Holiday request {requestId} not found.");

        if (request.Status != RequestStatuses.Pending)
        {
            throw new AppErrorException(409, $"Holiday request is already {request.Status}.");
        }

        var decider = await _users.GetByIdAsync(decidedByUserId, ct)
                      ?? throw new AppErrorException(403, "Decision maker not found.");
        var isSelfApproval = decider.EmployeeId == request.EmployeeId;

        var reservations = await _ledger.GetLedgerByRequestAsync(requestId, ct);
        var lots = await _ledger.GetLotsByEmployeeAsync(request.EmployeeId, ct);
        var entries = new List<LedgerEntryEntity>();
        var lotUpdates = new List<LotUpdate>();
        var now = DateTimeOffset.UtcNow;

        foreach (var reservation in reservations.Where(e => e.EntryType == LedgerEntryTypes.Reservation))
        {
            if (newStatus == RequestStatuses.Approved)
            {
                entries.Add(CreateLedgerEntry(
                    request.EmployeeId,
                    requestId,
                    reservation.LotId,
                    ParseAccount(request.Account),
                    LedgerEntryTypes.ReservationRelease,
                    -reservation.Hours,
                    request.StartDate,
                    decidedByUserId,
                    now));
                entries.Add(CreateLedgerEntry(
                    request.EmployeeId,
                    requestId,
                    reservation.LotId,
                    ParseAccount(request.Account),
                    LedgerEntryTypes.Usage,
                    reservation.Hours,
                    request.StartDate,
                    decidedByUserId,
                    now));
            }
            else
            {
                entries.Add(CreateLedgerEntry(
                    request.EmployeeId,
                    requestId,
                    reservation.LotId,
                    ParseAccount(request.Account),
                    LedgerEntryTypes.ReservationRelease,
                    -reservation.Hours,
                    request.StartDate,
                    decidedByUserId,
                    now));

                var lot = lots.FirstOrDefault(l => l.Id == reservation.LotId);
                if (lot is not null)
                {
                    lotUpdates.Add(new LotUpdate(
                        lot.Id,
                        lot.Version,
                        EngineMath.Round4(lot.RemainingHours - reservation.Hours)));
                }
            }
        }

        bool updated;
        try
        {
            updated = newStatus == RequestStatuses.Approved
                ? await _ledger.ApproveAsync(requestId, request.Version, decidedByUserId, isSelfApproval, note, entries, lotUpdates, ct)
                : await _ledger.RejectAsync(requestId, request.Version, decidedByUserId, isSelfApproval, note, entries, lotUpdates, ct);
        }
        catch (InvalidOperationException ex)
        {
            throw new AppErrorException(409, ex.Message);
        }

        if (!updated)
        {
            throw new AppErrorException(409, "Holiday request changed while being decided.");
        }

        return ToDto(await _ledger.GetByIdAsync(requestId, ct)
                     ?? throw new AppErrorException(404, $"Holiday request {requestId} not found."));
    }

    private async Task<Evaluation> EvaluateAsync(
        Guid employeeId,
        HolidayAccount account,
        DateOnly from,
        DateOnly to,
        CancellationToken ct)
    {
        if (to < from)
        {
            throw new AppErrorException(400, "Request end date cannot be before start date.");
        }

        var employee = await _employees.GetByIdAsync(employeeId, ct)
                       ?? throw new AppErrorException(404, $"Employee {employeeId} not found.");

        var violations = new List<string>();
        if (!employee.IsActive)
        {
            violations.Add("Employee is inactive.");
        }

        if (from < _clock.Today)
        {
            violations.Add("Past dates cannot be requested.");
        }

        var deadline = account == HolidayAccount.Weeks1To5
            ? new DateOnly(HolidayYearStartYear(from) + 1, 8, 31)
            : new DateOnly(from.Year, 12, 31);

        await EnsureAccrualsThroughAsync(employeeId, deadline > to ? deadline : to, ct);

        var accountCode = AccountCode(account);
        var lotEntities = (await _ledger.GetLotsByEmployeeAsync(employeeId, ct))
            .Where(l => l.Account == accountCode)
            .ToArray();
        var lots = lotEntities.Select(ToEngineLot).ToArray();

        var todayMonth = new DateOnly(_clock.Today.Year, _clock.Today.Month, 1);
        var balanceBefore = BalanceEngine.CurrentBalance(lots.Where(l => l.EarnedMonth <= todayMonth));
        var schedules = await GetScheduleRulesAsync(employeeId, ct);
        var calendar = await GetCalendarAsync(from, to, ct);
        var cost = DayCostEngine.CostForRange(from, to, schedules, calendar);

        var workingDates = new List<DateOnly>();
        for (var dayNumber = from.DayNumber; dayNumber <= to.DayNumber; dayNumber++)
        {
            var date = DateOnly.FromDayNumber(dayNumber);
            if (DayCostEngine.CostForDate(date, schedules, calendar) > 0)
            {
                workingDates.Add(date);
            }
        }

        if (cost.WorkingDayCount == 0)
        {
            violations.Add("Date range contains no working days.");
        }

        if (await _ledger.HasOverlapAsync(employeeId, from, to, null, ct))
        {
            violations.Add("Request overlaps an existing pending or approved request.");
        }

        var consumption = ConsumptionEngine.Consume(lots, account, from, cost.TotalHours);
        var hoursPerDay = GetHoursPerDay(from, schedules);
        var rules = await ResolveRulesAsync(from, ct);

        if (consumption.UnallocatedHours > 0)
        {
            if (account == HolidayAccount.Week6)
            {
                violations.Add("Week 6 cannot be used before it is earned.");
            }
            else
            {
                var maxDebt = BalanceEngine.DebtRules.MaxDebtHours(hoursPerDay, rules.MaxDebtDays);
                if (consumption.UnallocatedHours > maxDebt)
                {
                    violations.Add($"Debt cannot exceed {rules.MaxDebtDays} working days.");
                }
            }
        }

        var deadlineMonth = new DateOnly(deadline.Year, deadline.Month, 1);

        var futureAccruals = lots
            .Where(l => l.EarnedMonth > todayMonth && l.EarnedMonth <= deadlineMonth)
            .Select(l => new AccrualEntry(l.EarnedMonth, l.InitialHours, account));

        var existingRequests = await _ledger.GetByEmployeeAsync(employeeId, ct);
        var futureUsage = existingRequests
            .Where(r => r.Account == accountCode
                        && RequestStatuses.IsActiveBooking(r.Status)
                        && r.StartDate > _clock.Today
                        && r.EndDate <= deadline)
            .Select(r => r.CostHours)
            .Concat([cost.TotalHours]);

        var expiries = lots
            .Where(l => l.ExpiryDate > _clock.Today && l.ExpiryDate < deadline)
            .Select(l => l.RemainingHours);

        var projected = BalanceEngine.Project(
            balanceBefore,
            futureAccruals,
            futureUsage,
            expiries,
            hoursPerDay).ProjectedHours;

        if (account == HolidayAccount.Week6 && projected < 0)
        {
            violations.Add("Week 6 balance cannot be negative.");
        }

        if (account == HolidayAccount.Weeks1To5 && projected < 0)
        {
            violations.Add("Projected balance on 31 August must be at least 0.");
        }

        return new Evaluation(
            employee,
            account,
            lotEntities,
            consumption,
            cost,
            workingDates,
            balanceBefore,
            EngineMath.Round4(balanceBefore - cost.TotalHours),
            projected,
            violations);
    }

    private async Task EnsureAccrualsThroughAsync(Guid employeeId, DateOnly through, CancellationToken ct)
    {
        var employee = await _employees.GetByIdAsync(employeeId, ct)
                       ?? throw new AppErrorException(404, $"Employee {employeeId} not found.");

        await _ledger.ExpireDueLotsAsync(_clock.Today, employeeId, null, ct);

        var firstMonth = new DateOnly(employee.EmploymentStart.Year, employee.EmploymentStart.Month, 1);
        var throughMonth = new DateOnly(through.Year, through.Month, 1);
        if (throughMonth < firstMonth)
        {
            return;
        }

        var weeksStartYear = HolidayYearStartYear(employee.EmploymentStart);
        var weeksEndYear = HolidayYearStartYear(through);

        for (var year = weeksStartYear; year <= weeksEndYear; year++)
        {
            var entries = AccrualEngine.ForHolidayYear(
                year,
                HolidayAccount.Weeks1To5,
                AccrualEngine.FullTimeAnnualHoursWeeks1To5);

            foreach (var entry in entries.Where(e => e.EarnedMonth >= firstMonth && e.EarnedMonth <= throughMonth))
            {
                await InsertLotIfMissingAsync(
                    employeeId,
                    HolidayAccount.Weeks1To5,
                    entry,
                    new DateOnly(year, 9, 1),
                    new DateOnly(year + 1, 8, 31),
                    ct);
            }
        }

        for (var year = employee.EmploymentStart.Year; year <= through.Year; year++)
        {
            var entries = AccrualEngine.ForYear(
                year,
                HolidayAccount.Week6,
                AccrualEngine.FullTimeAnnualHoursWeek6);

            foreach (var entry in entries.Where(e => e.EarnedMonth >= firstMonth && e.EarnedMonth <= throughMonth))
            {
                await InsertLotIfMissingAsync(
                    employeeId,
                    HolidayAccount.Week6,
                    entry,
                    new DateOnly(year, 6, 1),
                    new DateOnly(year, 12, 31),
                    ct);
            }
        }
    }

    private async Task InsertLotIfMissingAsync(
        Guid employeeId,
        HolidayAccount account,
        AccrualEntry entry,
        DateOnly usageStart,
        DateOnly expiry,
        CancellationToken ct)
    {
        var existing = await _ledger.GetLotByKeyAsync(employeeId, AccountCode(account), entry.EarnedMonth, ct);
        if (existing is not null)
        {
            return;
        }

        var lotId = Guid.NewGuid();
        await _ledger.InsertLotAsync(new LotEntity
        {
            Id = lotId,
            EmployeeId = employeeId,
            Account = AccountCode(account),
            InitialHours = entry.Hours,
            RemainingHours = entry.Hours,
            EarnedMonth = entry.EarnedMonth,
            UsageStart = usageStart,
            ExpiryDate = expiry,
            Version = 0
        }, ct);

        await _ledger.InsertLedgerEntryAsync(CreateLedgerEntry(
            employeeId,
            null,
            lotId,
            account,
            LedgerEntryTypes.Accrual,
            entry.Hours,
            entry.EarnedMonth,
            null,
            DateTimeOffset.UtcNow), ct);
    }

    private async Task<IReadOnlyList<WorkScheduleRule>> GetScheduleRulesAsync(Guid employeeId, CancellationToken ct)
    {
        var schedules = await _schedules.GetByEmployeeAsync(employeeId, ct);
        if (schedules.Count == 0)
        {
            throw new AppErrorException(400, "Employee has no work schedule.");
        }

        var result = new List<WorkScheduleRule>(schedules.Count);
        foreach (var schedule in schedules)
        {
            var days = await _schedules.GetDaysAsync(schedule.Id, ct);
            result.Add(new WorkScheduleRule(
                schedule.EffectiveFrom,
                schedule.EffectiveTo,
                days.Select(d => new ScheduleDayRule(d.Weekday, d.StartTime, d.EndTime)).ToArray()));
        }

        return result;
    }

    private async Task<int> CalculateMaxWorkingDaysAsync(
        Guid employeeId,
        HolidayAccount account,
        DateOnly asOfDate,
        IReadOnlyList<WorkScheduleRule> schedules,
        CancellationToken ct)
    {
        var deadline = account == HolidayAccount.Weeks1To5
            ? new DateOnly(HolidayYearStartYear(asOfDate) + 1, 8, 31)
            : new DateOnly(asOfDate.Year, 12, 31);

        await EnsureAccrualsThroughAsync(employeeId, deadline > asOfDate ? deadline : asOfDate, ct);

        var accountCode = AccountCode(account);
        var lotEntities = (await _ledger.GetLotsByEmployeeAsync(employeeId, ct))
            .Where(l => l.Account == accountCode)
            .ToArray();
        var lots = lotEntities.Select(ToEngineLot).ToArray();
        var todayMonth = new DateOnly(_clock.Today.Year, _clock.Today.Month, 1);
        var balanceBefore = BalanceEngine.CurrentBalance(lots.Where(l => l.EarnedMonth <= todayMonth));

        var existingRequests = await _ledger.GetByEmployeeAsync(employeeId, ct);
        var approvedFuture = existingRequests
            .Where(r => r.Account == accountCode
                        && RequestStatuses.IsActiveBooking(r.Status)
                        && r.StartDate > _clock.Today
                        && r.EndDate <= deadline)
            .ToList();

        var hasOverlap = approvedFuture.Any(r => r.StartDate <= asOfDate && r.EndDate >= asOfDate);

        var maxDays = 0;
        var accumulatedCost = 0m;

        // Scan forward up to deadline (or 366 days) to find max contiguous working days from asOfDate.
        var limit = deadline < asOfDate.AddDays(366) ? deadline : asOfDate.AddDays(366);
        for (var day = asOfDate; day <= limit; day = day.AddDays(1))
        {
            if (hasOverlap && approvedFuture.Any(r => r.StartDate <= day && r.EndDate >= day))
            {
                break;
            }

            var dayCost = DayCostEngine.CostForDate(day, schedules, Array.Empty<CalendarDay>());
            if (dayCost <= 0)
            {
                continue;
            }

            var tentativeCost = accumulatedCost + dayCost;
            var consumption = ConsumptionEngine.Consume(lots, account, day, tentativeCost);
            var hoursPerDay = GetHoursPerDay(day, schedules);
            var unallocated = consumption.UnallocatedHours;
            if (unallocated > 0)
            {
                if (account == HolidayAccount.Week6)
                {
                    break;
                }

                var rules = await ResolveRulesAsync(day, ct);
                var maxDebt = BalanceEngine.DebtRules.MaxDebtHours(hoursPerDay, rules.MaxDebtDays);
                if (unallocated > maxDebt)
                {
                    break;
                }
            }

            var deadlineMonth = new DateOnly(deadline.Year, deadline.Month, 1);
            var futureAccruals = lots
                .Where(l => l.EarnedMonth > todayMonth && l.EarnedMonth <= deadlineMonth)
                .Select(l => new AccrualEntry(l.EarnedMonth, l.InitialHours, account));
            var futureUsage = approvedFuture
                .Select(r => r.CostHours)
                .Concat([tentativeCost]);
            var expiries = lots
                .Where(l => l.ExpiryDate > _clock.Today && l.ExpiryDate < deadline)
                .Select(l => l.RemainingHours);
            var projected = BalanceEngine.Project(balanceBefore, futureAccruals, futureUsage, expiries, hoursPerDay).ProjectedHours;
            if (projected < 0)
            {
                break;
            }

            accumulatedCost = tentativeCost;
            maxDays++;
        }

        return maxDays;
    }

    private async Task<IReadOnlyList<CalendarDay>> GetCalendarAsync(DateOnly from, DateOnly to, CancellationToken ct)
    {
        var days = await _ledger.GetCalendarDaysAsync(from, to, ct);
        return days.Select(d => new CalendarDay(d.Date, ParseCalendarType(d.Type))).ToArray();
    }

    private static decimal GetHoursPerDay(DateOnly date, IReadOnlyList<WorkScheduleRule> schedules)
    {
        var hours = DayCostEngine.ScheduledHoursForWeekday(date, schedules);
        return hours > 0 ? hours : DefaultHoursPerWorkingDay;
    }

    private static int HolidayYearStartYear(DateOnly date) => date.Month >= 9 ? date.Year : date.Year - 1;

    private static string AccountCode(HolidayAccount account) => account.ToString();

    private static HolidayAccount ParseAccount(string account) =>
        Enum.Parse<HolidayAccount>(account);

    private static CalendarDayType ParseCalendarType(string type) => type switch
    {
        CalendarDayTypes.PublicHoliday => CalendarDayType.PublicHoliday,
        CalendarDayTypes.CompanyDayOff => CalendarDayType.CompanyDayOff,
        _ => CalendarDayType.Working
    };

    private static EngineLot ToEngineLot(LotEntity lot) => new(
        lot.Id,
        ParseAccount(lot.Account),
        lot.InitialHours,
        lot.RemainingHours,
        lot.EarnedMonth,
        lot.UsageStart,
        lot.ExpiryDate,
        lot.Version);

    public async Task<ExpiryRunResultDto> ExpireDueLotsAsync(Guid? employeeId, Guid? actorUserId, CancellationToken ct = default)
    {
        var count = await _ledger.ExpireDueLotsAsync(_clock.Today, employeeId, actorUserId, ct);
        return new ExpiryRunResultDto(_clock.Today, count);
    }

    public async Task<ScheduleConversionDto> ConvertScheduleAsync(
        Guid employeeId,
        WorkScheduleInput newSchedule,
        Guid? decidedBy,
        CancellationToken ct = default)
    {
        var effectiveFrom = newSchedule.EffectiveFrom;
        var priorDate = effectiveFrom.AddDays(-1);
        var newDays = newSchedule.Days
            .Select(d => new ScheduleDayRule(d.Weekday, d.StartTime, d.EndTime))
            .ToArray();
        var newHoursPerDay = AverageHoursPerDay(newDays);
        if (newHoursPerDay <= 0)
        {
            throw new AppErrorException(400, "New work schedule has no working hours.");
        }

        var allRules = await GetScheduleRulesAsync(employeeId, ct);
        var oldRules = allRules.Where(s => s.EffectiveFrom < effectiveFrom).ToArray();
        var oldRule = oldRules
                          .Where(s => s.EffectiveFrom <= priorDate && (s.EffectiveTo is null || priorDate <= s.EffectiveTo))
                          .OrderByDescending(s => s.EffectiveFrom)
                          .FirstOrDefault()
                      ?? oldRules.OrderByDescending(s => s.EffectiveFrom).FirstOrDefault()
                      ?? throw new AppErrorException(409, "No previous work schedule exists to convert from.");
        var oldHoursPerDay = AverageHoursPerDay(oldRule.Days);
        if (oldHoursPerDay <= 0)
        {
            throw new AppErrorException(409, "Previous work schedule has no working hours to convert.");
        }

        var lots = await _ledger.GetLotsByEmployeeAsync(employeeId, ct);
        var reservedByLot = new Dictionary<Guid, decimal>();
        var newCostByLot = new Dictionary<Guid, decimal>();
        var requestUpdates = new List<RequestCostUpdate>();
        var requests = (await _ledger.GetByEmployeeAsync(employeeId, ct))
            .Where(r => r.Status is RequestStatuses.Pending or RequestStatuses.Approved or RequestStatuses.CancellationPending
                        && r.EndDate >= effectiveFrom)
            .ToArray();

        foreach (var request in requests)
        {
            var calendarFrom = request.StartDate < effectiveFrom ? request.StartDate : effectiveFrom;
            var calendarTo = request.EndDate;
            var calendar = await GetCalendarAsync(calendarFrom, calendarTo, ct);
            var preCost = request.StartDate < effectiveFrom
                ? DayCostEngine.CostForRange(request.StartDate, priorDate, oldRules, calendar).TotalHours
                : 0m;
            var postCost = DayCostEngine.CostForRange(
                request.StartDate < effectiveFrom ? effectiveFrom : request.StartDate,
                calendarTo,
                allRules,
                calendar).TotalHours;
            var newCost = EngineMath.Round4(preCost + postCost);
            requestUpdates.Add(new RequestCostUpdate(request.Id, request.Version, newCost));

            var activeEntryType = request.Status == RequestStatuses.Pending
                ? LedgerEntryTypes.Reservation
                : LedgerEntryTypes.Usage;
            var allocations = (await _ledger.GetLedgerByRequestAsync(request.Id, ct))
                .Where(e => e.EntryType == activeEntryType
                            && e.LotId is not null
                            && e.Hours < 0)
                .GroupBy(e => e.LotId!.Value)
                .ToDictionary(g => g.Key, g => -g.Sum(e => e.Hours));
            var allocatedTotal = allocations.Values.Sum();
            foreach (var (lotId, hours) in allocations)
            {
                reservedByLot[lotId] = EngineMath.Round4(reservedByLot.GetValueOrDefault(lotId) + hours);
                var recosted = allocatedTotal > 0
                    ? EngineMath.Round4(hours * newCost / allocatedTotal)
                    : hours;
                newCostByLot[lotId] = EngineMath.Round4(newCostByLot.GetValueOrDefault(lotId) + recosted);
            }
        }

        var now = DateTimeOffset.UtcNow;
        var lotUpdates = new List<LotUpdate>();
        var entries = new List<LedgerEntryEntity>();
        var note = $"Schedule changed from {oldHoursPerDay} h/day to {newHoursPerDay} h/day; days preserved.";

        foreach (var lot in lots)
        {
            var oldReserved = reservedByLot.GetValueOrDefault(lot.Id);
            var newReserved = newCostByLot.GetValueOrDefault(lot.Id);
            var converted = EngineMath.Round4(
                (lot.RemainingHours + oldReserved) / oldHoursPerDay * newHoursPerDay - newReserved);
            var delta = EngineMath.Round4(converted - lot.RemainingHours);
            lotUpdates.Add(new LotUpdate(lot.Id, lot.Version, converted));
            entries.Add(CreateLedgerEntry(
                employeeId,
                null,
                lot.Id,
                ParseAccount(lot.Account),
                LedgerEntryTypes.ScheduleChangeAdjustment,
                delta,
                effectiveFrom,
                decidedBy,
                now,
                note));
        }

        try
        {
            await _ledger.ApplyScheduleConversionAsync(
                new ScheduleConversionBatch(lotUpdates, requestUpdates, entries), ct);
        }
        catch (InvalidOperationException ex)
        {
            throw new AppErrorException(409, ex.Message);
        }

        return new ScheduleConversionDto(
            employeeId,
            effectiveFrom,
            oldHoursPerDay,
            newHoursPerDay,
            lotUpdates.Count,
            requestUpdates.Count);
    }

    private static decimal AverageHoursPerDay(IReadOnlyList<ScheduleDayRule> days)
    {
        var total = 0m;
        foreach (var day in days)
        {
            total += (decimal)(day.EndTime - day.StartTime).TotalHours;
        }

        return EngineMath.Round4(total / 5m);
    }

    private static LedgerEntryEntity CreateLedgerEntry(
        Guid employeeId,
        Guid? requestId,
        Guid? lotId,
        HolidayAccount account,
        string entryType,
        decimal hours,
        DateOnly occurredOn,
        Guid? createdBy,
        DateTimeOffset now,
        string? note = null,
        string ruleSetVersion = "v1") => new()
    {
        Id = Guid.NewGuid(),
        EmployeeId = employeeId,
        RequestId = requestId,
        LotId = lotId,
        Account = AccountCode(account),
        EntryType = entryType,
        Hours = EngineMath.Round4(hours),
        OccurredOn = occurredOn,
        CreatedBy = createdBy,
        Note = note,
        RuleSetVersion = ruleSetVersion,
        CreatedAt = now,
        Version = 0
    };

    public async Task<TransferRequestDto> SubmitTransferAsync(Guid employeeId, Guid submittedByUserId, SubmitTransferDto request, CancellationToken ct = default)
    {
        var rules = await ResolveRulesAsync(_clock.Today, ct);
        var allowTransfer = _rules is null ? _allowTransfer : rules.AllowTransfer;
        if (!allowTransfer)
        {
            throw new AppErrorException(409, "Overførsel af ferie er ikke aktiveret i den aktuelle politik.");
        }

        if (request.Hours <= 0)
        {
            throw new AppErrorException(400, "Antal timer skal være større end 0.");
        }

        if (!request.WrittenAgreement)
        {
            throw new AppErrorException(400, "Der kræves en skriftlig aftale for overførsel af ferie.");
        }

        var employee = await _employees.GetByIdAsync(employeeId, ct)
                       ?? throw new AppErrorException(404, $"Employee {employeeId} not found.");

        var schedules = await GetScheduleRulesAsync(employeeId, ct);
        var hoursPerDay = GetHoursPerDay(_clock.Today, schedules);
        var maxDays = rules.TransferMaxDays > 0 ? rules.TransferMaxDays : 5;
        var maxHours = EngineMath.Round4((decimal)maxDays * hoursPerDay);
        var requestedHours = EngineMath.Round4(request.Hours);

        if (requestedHours > maxHours)
        {
            throw new AppErrorException(409, $"Der kan højst overføres {maxDays} dage ({maxHours} timer) pr. konto/periode.");
        }
        var deadline = request.Account == HolidayAccount.Weeks1To5
            ? new DateOnly(HolidayYearStartYear(_clock.Today) + 1, 12, 31)
            : new DateOnly(_clock.Today.Year, 9, 30);

        if (_clock.Today > deadline)
        {
            throw new AppErrorException(409, "Fristen for overfÃ¸rsel er overskredet.");
        }

        // Ensure accruals are materialized and pick source lots (oldest expiry first) with enough remaining hours.
        await EnsureAccrualsThroughAsync(employeeId, _clock.Today, ct);
        var accountCode = AccountCode(request.Account);
        var lots = (await _ledger.GetLotsByEmployeeAsync(employeeId, ct))
            .Where(l => l.Account == accountCode && l.RemainingHours > 0 && l.ExpiryDate >= _clock.Today)
            .OrderBy(l => l.ExpiryDate)
            .ThenBy(l => l.EarnedMonth)
            .ToList();

        var available = EngineMath.Round4(lots.Sum(l => l.RemainingHours));
        if (available < requestedHours)
        {
            throw new AppErrorException(409, "Der er ikke nok resterende ferietimer pÃ¥ kontoen til overfÃ¸rslen.");
        }

        var sourceLot = lots.First();
        var nextUsageStart = request.Account == HolidayAccount.Weeks1To5
            ? new DateOnly(sourceLot.UsageStart.Year + 1, 9, 1)
            : new DateOnly(sourceLot.UsageStart.Year + 1, 5, 1);
        var targetExpiry = request.Account == HolidayAccount.Weeks1To5
            ? new DateOnly(nextUsageStart.Year + 1, 12, 31)
            : new DateOnly(nextUsageStart.Year, 12, 31);

        var entity = new TransferRequestEntity
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            Account = accountCode,
            Hours = requestedHours,
            Status = RequestStatuses.Pending,
            WrittenAgreement = request.WrittenAgreement,
            Note = request.Note?.Trim(),
            SubmittedBy = submittedByUserId,
            SubmittedAt = DateTimeOffset.UtcNow,
            DeadlineDate = deadline,
            TargetUsageStart = nextUsageStart,
            TargetExpiryDate = targetExpiry,
            Version = 1
        };

        await _ledger.InsertTransferAsync(entity, ct);
        return ToDto(entity);
    }

    public async Task<TransferRequestDto> DecideTransferAsync(Guid transferId, Guid decidedByUserId, bool approve, string? note, CancellationToken ct = default)
    {
        var transfer = await _ledger.GetTransferByIdAsync(transferId, ct)
                       ?? throw new AppErrorException(404, $"Transfer request {transferId} not found.");

        if (transfer.Status != RequestStatuses.Pending)
        {
            throw new AppErrorException(409, "Kun afventende overfÃ¸rselsanmodninger kan behandles.");
        }

        var decider = await _users.GetByIdAsync(decidedByUserId, ct)
                      ?? throw new AppErrorException(403, "Decision maker not found.");
        var isSelfApproval = decider.EmployeeId == transfer.EmployeeId;
        var now = DateTimeOffset.UtcNow;
        var entries = new List<LedgerEntryEntity>();
        var updates = new List<LotUpdate>();

        if (approve)
        {
            if (_clock.Today > transfer.DeadlineDate)
            {
                throw new AppErrorException(409, "Fristen for overfÃ¸rsel er overskredet.");
            }

            await EnsureAccrualsThroughAsync(transfer.EmployeeId, _clock.Today, ct);
            var lots = (await _ledger.GetLotsByEmployeeAsync(transfer.EmployeeId, ct))
                .Where(l => l.Account == transfer.Account && l.RemainingHours > 0 && l.ExpiryDate >= _clock.Today)
                .OrderBy(l => l.ExpiryDate)
                .ThenBy(l => l.EarnedMonth)
                .ToList();

            var remainingToTransfer = transfer.Hours;
            foreach (var lot in lots)
            {
                if (remainingToTransfer <= 0) break;
                var take = Math.Min(lot.RemainingHours, remainingToTransfer);
                updates.Add(new LotUpdate(lot.Id, lot.Version, EngineMath.Round4(lot.RemainingHours - take)));
                entries.Add(CreateLedgerEntry(
                    transfer.EmployeeId,
                    null,
                    lot.Id,
                    ParseAccount(transfer.Account),
                    LedgerEntryTypes.TransferOut,
                    -take,
                    _clock.Today,
                    decidedByUserId,
                    now));
                remainingToTransfer = EngineMath.Round4(remainingToTransfer - take);
            }

            if (remainingToTransfer > 0)
            {
                throw new AppErrorException(409, "Der er ikke nok resterende ferietimer pÃ¥ kontoen til overfÃ¸rslen.");
            }

            var targetLot = await _ledger.GetLotByKeyAsync(transfer.EmployeeId, transfer.Account, transfer.TargetUsageStart, ct);
            if (targetLot is null)
            {
                targetLot = new HolidayLotEntity
                {
                    Id = Guid.NewGuid(),
                    EmployeeId = transfer.EmployeeId,
                    Account = transfer.Account,
                    InitialHours = 0m,
                    RemainingHours = 0m,
                    EarnedMonth = transfer.TargetUsageStart,
                    UsageStart = transfer.TargetUsageStart,
                    ExpiryDate = transfer.TargetExpiryDate,
                    Version = 1
                };
                await _ledger.InsertLotAsync(targetLot, ct);
            }

            // refresh target lot version after potential insert
            targetLot = await _ledger.GetLotByKeyAsync(transfer.EmployeeId, transfer.Account, transfer.TargetUsageStart, ct)
                        ?? throw new AppErrorException(500, "Target transfer lot missing.");

            updates.Add(new LotUpdate(targetLot.Id, targetLot.Version, EngineMath.Round4(targetLot.RemainingHours + transfer.Hours)));
            entries.Add(CreateLedgerEntry(
                transfer.EmployeeId,
                null,
                targetLot.Id,
                ParseAccount(transfer.Account),
                LedgerEntryTypes.TransferIn,
                transfer.Hours,
                _clock.Today,
                decidedByUserId,
                now));
        }

        var newStatus = approve ? RequestStatuses.Approved : RequestStatuses.Rejected;
        bool updated;
        try
        {
            updated = await _ledger.DecideTransferAsync(
                transfer.Id,
                transfer.Version,
                newStatus,
                decidedByUserId,
                isSelfApproval,
                note,
                now,
                entries,
                updates,
                ct);
        }
        catch (InvalidOperationException ex)
        {
            throw new AppErrorException(409, ex.Message);
        }

        if (!updated)
        {
            throw new AppErrorException(409, "OverfÃ¸rselsanmodningen blev Ã¦ndret under behandlingen.");
        }

        return ToDto(await _ledger.GetTransferByIdAsync(transferId, ct)
                     ?? throw new AppErrorException(404, $"Transfer request {transferId} not found."));
    }

    public async Task<List<TransferRequestDto>> GetTransfersAsync(Guid employeeId, CancellationToken ct = default)
    {
        var transfers = await _ledger.GetTransfersByEmployeeAsync(employeeId, ct);
        return transfers.Select(ToDto).ToList();
    }

    public async Task<List<TransferRequestDto>> GetPendingTransfersAsync(CancellationToken ct = default)
    {
        var transfers = await _ledger.GetPendingTransfersAsync(ct);
        return transfers.Select(ToDto).ToList();
    }

    private static TransferRequestDto ToDto(TransferRequestEntity t) => new(
        t.Id,
        t.EmployeeId,
        ParseAccount(t.Account),
        t.Hours,
        t.Status,
        t.WrittenAgreement,
        t.Note,
        t.SubmittedAt,
        t.DecidedAt,
        t.DecisionNote,
        t.IsSelfApproval,
        t.DeadlineDate,
        t.TargetUsageStart,
        t.TargetExpiryDate);

    private static HolidayRequestDto ToDto(HolidayRequestEntity r) => new(
        r.Id,
        r.EmployeeId,
        ParseAccount(r.Account),
        r.StartDate,
        r.EndDate,
        r.CostHours,
        r.Status,
        r.CreatedAt,
        r.DecidedAt,
        r.DecisionNote,
        r.IsSelfApproval,
        r.CancellationRequestedAt,
        r.CancellationReason,
        r.CancellationDecidedAt,
        r.CancellationDecisionNote,
        r.CancelledAt);

    private sealed record Evaluation(
        EmployeeEntity Employee,
        HolidayAccount Account,
        LotEntity[] AccountLotEntities,
        ConsumptionResult Consumption,
        RangeCostResult Cost,
        IReadOnlyList<DateOnly> WorkingDates,
        decimal BalanceBefore,
        decimal BalanceAfter,
        decimal ProjectedAtAug31,
        IReadOnlyList<string> Violations);
}


