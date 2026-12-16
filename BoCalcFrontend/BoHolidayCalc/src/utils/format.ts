import { HolidayAccount } from '../api/api'

const hoursFormatter = new Intl.NumberFormat('da-DK', {
  minimumFractionDigits: 2,
  maximumFractionDigits: 2,
})

export function formatHours(hours: number): string {
  return `${hoursFormatter.format(hours)} timer`
}

export function formatDecimal(value: number): string {
  return hoursFormatter.format(value)
}

export function formatDate(value: string): string {
  const date = new Date(`${value}T00:00:00`)
  return new Intl.DateTimeFormat('da-DK', {
    day: '2-digit',
    month: '2-digit',
    year: 'numeric',
  }).format(date)
}

export function formatPeriod(from: string, to: string): string {
  return `${formatDate(from)} – ${formatDate(to)}`
}

export function accountLabel(account: HolidayAccount): string {
  return account === HolidayAccount.Weeks1To5 ? 'Uger 1–5' : '6. ferieuge'
}

export function statusLabel(status: string): string {
  switch (status) {
    case 'Pending':
      return 'Afventer'
    case 'Approved':
      return 'Godkendt'
    case 'Rejected':
      return 'Afvist'
    case 'CancellationPending':
      return 'Annullering afventer'
    case 'Cancelled':
      return 'Annulleret'
    default:
      return status
  }
}

export function statusClass(status: string): string {
  return `status status-${status.toLowerCase()}`
}

export function entryTypeLabel(entryType: string): string {
  switch (entryType) {
    case 'Accrual':
      return 'Optjening'
    case 'Reservation':
      return 'Reserveret'
    case 'ReservationRelease':
      return 'Reservation frigivet'
    case 'Usage':
      return 'Forbrug'
    case 'Cancellation':
      return 'Annullering'
    case 'TransferOut':
      return 'Overf�rsel ud'
    case 'TransferIn':
      return 'Overf�rsel ind'
    case 'ScheduleChangeAdjustment':
      return 'Arbejdsplansændring'

    default:
      return entryType
  }
}

export function entryTypeClass(entryType: string): string {
  return `ledger-type ledger-type-${entryType.toLowerCase()}`
}

export function roleLabel(role: string): string {
  switch (role) {
    case 'Employee':
      return 'Medarbejder'
    case 'Accountant':
      return 'Økonomi'
    case 'SystemOwner':
      return 'Ledelse'
    default:
      return role
  }
}

export function employeeName(
  employee: { firstName: string; lastName: string } | undefined,
): string {
  return employee ? `${employee.firstName} ${employee.lastName}` : 'Ukendt'
}
