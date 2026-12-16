import { isAxiosError, type AxiosResponse } from 'axios'
import { HolidayCalcApi } from './api'
import type {
  CancelRequestDto,
  DecideCancellationDto,
  DecideRequestDto,
  LoginRequest,
  PreviewRequestDto,
  SubmitRequestDto,
} from './api'
import type {
  BalanceDto,
  CalendarDto,
  CalendarMode,
  CreateUserRequest,
  DepartmentDto,
  EmployeeDto,
  HolidayRequestDto,
  LedgerEntryDto,
  LoginResponse,
  ProjectionDto,
  RequestPreviewDto,
  TransferRequestDto,
  UserDto,
  WorkScheduleDto,
  WorkScheduleInput,
} from '../types'

const TOKEN_KEY = 'boholidaycalc.token'
const baseURL = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5234'

const api = new HolidayCalcApi<string>({
  baseURL,
  secure: true,
  securityWorker: (token) =>
    token ? { headers: { Authorization: `Bearer ${token}` } } : {},
})

const initialToken = sessionStorage.getItem(TOKEN_KEY)
api.setSecurityData(initialToken)
if (initialToken) {
  api.instance.defaults.headers.common.Authorization = `Bearer ${initialToken}`
}

export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
  }
}

export function getToken(): string | null {
  return sessionStorage.getItem(TOKEN_KEY)
}

export function setToken(token: string): void {
  sessionStorage.setItem(TOKEN_KEY, token)
  api.setSecurityData(token)
  api.instance.defaults.headers.common.Authorization = `Bearer ${token}`
}

export function clearToken(): void {
  sessionStorage.removeItem(TOKEN_KEY)
  api.setSecurityData(null)
  delete api.instance.defaults.headers.common.Authorization
}

function problemMessage(data: unknown, fallback: string): string {
  if (data && typeof data === 'object') {
    const problem = data as { title?: string; detail?: string }
    return problem.detail ?? problem.title ?? fallback
  }
  return fallback
}

async function call<T>(
  request: Promise<AxiosResponse<unknown>>,
  requestToken: string | null = getToken(),
): Promise<T> {
  try {
    const response = await request
    return response.data as T
  } catch (error: unknown) {
    if (isAxiosError(error)) {
      const status = error.response?.status ?? 0
      const message = problemMessage(error.response?.data, error.message)

      // A late 401 from a request made with an old token must not log out a
      // session that has already replaced it (e.g. after a server restart).
      if (status === 401 && requestToken === getToken()) {
        clearToken()
        window.dispatchEvent(new Event('boholidaycalc:unauthorized'))
      }

      throw new ApiError(status, message)
    }
    throw error
  }
}

export const holidayCalcApi = {
  login: (data: LoginRequest) => call<LoginResponse>(api.auth.login(data)),
  me: () => call<UserDto>(api.auth.getCurrentUser()),
  users: () => call<UserDto[]>(api.instance.get('/users')),
  createUser: (data: CreateUserRequest) => call<UserDto>(api.instance.post('/users', data)),
  deleteUser: (id: string) => call<void>(api.instance.delete(`/users/${id}`)),
  departments: () => call<DepartmentDto[]>(api.departments.getDepartments()),
  employees: () => call<EmployeeDto[]>(api.employees.getEmployees()),
  employee: (id: string) => call<EmployeeDto>(api.employees.getEmployee(id)),
  employeeBalance: (id: string) =>
    call<BalanceDto>(api.employees.getEmployeeBalance(id)),
  employeeRequests: (id: string) =>
    call<HolidayRequestDto[]>(api.employees.getEmployeeHolidayRequests(id)),
  employeeLedger: (id: string) =>
    call<LedgerEntryDto[]>(api.employees.getEmployeeLedger(id)),
  employeeSchedules: (id: string) =>
    call<WorkScheduleDto[]>(api.instance.get(`/employees/${id}/schedules`)),
  createEmployeeSchedule: (id: string, data: WorkScheduleInput) =>
    call<WorkScheduleDto>(api.instance.post(`/employees/${id}/schedules`, data)),
  balance: () => call<BalanceDto>(api.balance.getOwnBalance()),
  projection: (asOfDate: string) =>
    call<ProjectionDto>(api.instance.get('/projection', { params: { asOfDate } })),
  employeeProjection: (id: string, asOfDate: string) =>
    call<ProjectionDto>(api.instance.get(`/employees/${id}/projection`, { params: { asOfDate } })),
  requests: () => call<HolidayRequestDto[]>(api.requests.getOwnHolidayRequests()),
  ledger: () => call<LedgerEntryDto[]>(api.ledger.getOwnLedger()),
  calendar: (year: number, mode: CalendarMode) =>
    call<CalendarDto>(api.calendar.getCalendar({ year, mode })),
  preview: (data: PreviewRequestDto) =>
    call<RequestPreviewDto>(api.requests.previewOwnHolidayRequest(data)),
  submit: (data: SubmitRequestDto) =>
    call<HolidayRequestDto>(api.requests.submitHolidayRequest(data)),
  approve: (id: string, data: DecideRequestDto) =>
    call<HolidayRequestDto>(api.requests.approveHolidayRequest(id, data)),
  reject: (id: string, data: DecideRequestDto) =>
    call<HolidayRequestDto>(api.requests.rejectHolidayRequest(id, data)),
  cancel: (id: string, data: CancelRequestDto) =>
    call<HolidayRequestDto>(api.requests.submitCancellationRequest(id, data)),
  approveCancellation: (id: string, data: DecideCancellationDto) =>
    call<HolidayRequestDto>(api.requests.approveCancellationRequest(id, data)),
  rejectCancellation: (id: string, data: DecideCancellationDto) =>
    call<HolidayRequestDto>(api.requests.rejectCancellationRequest(id, data)),
  transfers: () => call<TransferRequestDto[]>(api.instance.get('/transfers')),
  pendingTransfers: () => call<TransferRequestDto[]>(api.instance.get('/transfers/pending')),
  submitTransfer: (data: { account: import('../api/api').HolidayAccount; hours: number; writtenAgreement: boolean; note?: string | null }) =>
    call<TransferRequestDto>(api.instance.post('/transfers', data)),
  approveTransfer: (id: string, data: { note?: string | null }) =>
    call<TransferRequestDto>(api.instance.post('/transfers/' + id + '/approve', data)),
  rejectTransfer: (id: string, data: { note?: string | null }) =>
    call<TransferRequestDto>(api.instance.post('/transfers/' + id + '/reject', data)),
  expireDueLots: (employeeId?: string) =>
    call<import('../types').ExpiryRunResultDto>(api.instance.post('/admin/expire', null, { params: employeeId ? { employeeId } : undefined })),
  calendarDays: (year?: number) =>
    call<import('../types').CalendarDayAdminDto[]>(api.instance.get('/calendar-days', { params: year ? { year } : undefined })),
  upsertCalendarDay: (data: { date: string; type: string; label?: string | null }) =>
    call<import('../types').CalendarDayAdminDto>(api.instance.post('/calendar-days', data)),
  deleteCalendarDay: (date: string) =>
    call<void>(api.instance.delete('/calendar-days/' + date)),
  presets: () => call<import('../types').PresetDto[]>(api.instance.get('/presets')),
  ruleSets: () => call<import('../types').RuleSetDto[]>(api.instance.get('/rule-sets')),
  createRuleSet: (data: { name: string; presetKey?: string | null; isActive: boolean }) =>
    call<import('../types').RuleSetDto>(api.instance.post('/rule-sets', data)),
  ruleSetParameters: (id: string) => call<import('../types').RuleParameterDto[]>(api.instance.get('/rule-sets/' + id + '/parameters')),
  addRuleSetParameter: (id: string, data: { key: string; value: string; effectiveFrom: string }) =>
    call<import('../types').RuleParameterDto>(api.instance.post('/rule-sets/' + id + '/parameters', data)),
}
