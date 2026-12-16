import type { HolidayAccount } from './api/api'

export interface LoginResponse {
  token: string
  user: UserDto
}

export interface DepartmentDto {
  id: string
  name: string
  isActive: boolean
}

export interface EmployeeDto {
  id: string
  firstName: string
  lastName: string
  orgEmail: string
  departmentId: string
  employmentType: string
  employmentStart: string
  employmentEnd: string | null
  isActive: boolean
}

export interface UserDto {
  id: string
  email: string
  displayName: string
  role: string
  employeeId: string | null
}

export interface CreateUserRequest {
  email: string
  displayName: string
  password: string
  role: string
  employeeId: string | null
}

export interface LotDto {
  id: string
  account: HolidayAccount
  earnedMonth: string
  usageStart: string
  expiryDate: string
  initialHours: number
  remainingHours: number
}

export interface BalanceDto {
  hours: number
  dayEquivalent: number
  lots: LotDto[]
}

export interface ProjectionAccountDto {
  account: HolidayAccount
  asOfDate: string
  currentHours: number
  projectedHours: number
  dayEquivalent: number
  maxConsecutiveWorkingDays: number
}

export interface ProjectionDto {
  asOfDate: string
  accounts: ProjectionAccountDto[]
}

export interface RequestPreviewDto {
  costHours: number
  workingDays: number
  workingDates: string[]
  balanceBefore: number
  balanceAfter: number
  projectedAtAug31: number
  violations: string[]
}

export interface HolidayRequestDto {
  id: string
  employeeId: string
  account: HolidayAccount
  from: string
  to: string
  costHours: number
  status: string
  createdAt: string
  decidedAt: string | null
  decisionNote: string | null
  isSelfApproval: boolean
  cancellationRequestedAt: string | null
  cancellationReason: string | null
  cancellationDecidedAt: string | null
  cancellationDecisionNote: string | null
  cancelledAt: string | null
}

export interface LedgerEntryDto {
  id: string
  requestId: string | null
  lotId: string | null
  account: HolidayAccount
  entryType: string
  hours: number
  occurredOn: string
  createdAt: string
  note: string | null
}

export interface WorkScheduleDayDto {
  weekday: number
  startTime: string
  endTime: string
}

export interface WorkScheduleDto {
  id: string
  employeeId: string
  effectiveFrom: string
  effectiveTo: string | null
  label: string
  days: WorkScheduleDayDto[]
}

export interface WorkScheduleInput {
  effectiveFrom: string
  effectiveTo: string | null
  label: string
  days: WorkScheduleDayDto[]
}

export type CalendarMode = 'HolidayYear' | 'CalendarYear'

export interface CalendarPeriodDto {
  year: number
  mode: CalendarMode
  from: string
  to: string
  label: string
}

export interface CalendarEmployeeDto {
  id: string
  firstName: string
  lastName: string
  orgEmail: string
  departmentId: string
}

export interface CalendarDepartmentDto {
  id: string
  name: string
  employees: CalendarEmployeeDto[]
}

export interface CalendarEntryDto {
  requestId: string
  employeeId: string
  departmentId: string
  account: HolidayAccount
  from: string
  to: string
  status: string
}

export interface CalendarDayDto {
  date: string
  type: string
  label: string | null
}

export interface CalendarDto {
  period: CalendarPeriodDto
  departments: CalendarDepartmentDto[]
  approved: CalendarEntryDto[]
  pending: CalendarEntryDto[]
  days: CalendarDayDto[]
}

export interface InboxRequestDto extends HolidayRequestDto {
  employeeName: string
  departmentName: string
}

export type TransferRequestDto = {
  id: string
  employeeId: string
  account: HolidayAccount
  hours: number
  status: string
  writtenAgreement: boolean
  note: string | null
  submittedAt: string
  decidedAt: string | null
  decisionNote: string | null
  isSelfApproval: boolean
  deadlineDate: string
  targetUsageStart: string
  targetExpiryDate: string
}

export type SubmitTransferDto = {
  account: HolidayAccount
  hours: number
  writtenAgreement: boolean
  note?: string | null
}

export type DecideTransferDto = {
  note?: string | null
}

export type ExpiryRunResultDto = {
  asOfDate: string
  expiredLots: number
}

export type RuleSetDto = {
  id: string
  name: string
  presetKey: string | null
  isActive: boolean
  createdAt: string
}

export type RuleParameterDto = {
  id: string
  ruleSetId: string
  key: string
  value: string
  effectiveFrom: string
}

export type PresetDto = {
  key: string
  name: string
  parameters: { key: string; value: string }[]
}

export type CalendarDayAdminDto = {
  date: string
  type: string
  label: string | null
}
