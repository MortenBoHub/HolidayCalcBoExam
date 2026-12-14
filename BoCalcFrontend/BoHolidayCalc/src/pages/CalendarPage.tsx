import { useCallback, useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { holidayCalcApi } from '../api/client'
import { homeForRole, ROLE_EMPLOYEE } from '../auth/roles'
import { useAuth } from '../auth/useAuth'
import type {
  CalendarDayDto,
  CalendarDto,
  CalendarEntryDto,
  CalendarMode,
} from '../types'
import { accountLabel, formatDate } from '../utils/format'

interface MonthColumn {
  key: string
  label: string
  shortLabel: string
  year: number
  month: number
}

interface MonthDay {
  key: string
  day: number
  working: boolean
  typeLabel: string
  absences: CalendarEntryDto[]
  pending: CalendarEntryDto[]
  present: number | null
}

type EntryMap = Map<string, CalendarEntryDto[]>
type DayMap = Map<string, CalendarDayDto>

const weekdayLabels = ['Man', 'Tir', 'Ons', 'Tor', 'Fre', 'Lør', 'Søn']

function parseIsoDate(value: string): Date {
  const [year, month, day] = value.split('-').map(Number)
  return new Date(year, month - 1, day)
}

function toIsoDate(value: Date): string {
  const year = value.getFullYear()
  const month = String(value.getMonth() + 1).padStart(2, '0')
  const day = String(value.getDate()).padStart(2, '0')
  return `${year}-${month}-${day}`
}

function daysInMonth(year: number, month: number): number {
  return new Date(year, month, 0).getDate()
}

function capitalize(value: string): string {
  return value.charAt(0).toUpperCase() + value.slice(1)
}

function monthColumns(calendar: CalendarDto): MonthColumn[] {
  const columns: MonthColumn[] = []
  const end = calendar.period.to.slice(0, 7)
  let cursor = parseIsoDate(`${calendar.period.from.slice(0, 7)}-01`)

  while (toIsoDate(cursor).slice(0, 7) <= end) {
    const year = cursor.getFullYear()
    const month = cursor.getMonth() + 1
    const shortLabel = capitalize(
      new Intl.DateTimeFormat('da-DK', { month: 'short' })
        .format(new Date(year, month - 1, 1))
        .replace('.', ''),
    )

    columns.push({
      key: `${year}-${String(month).padStart(2, '0')}`,
      label: capitalize(
        new Intl.DateTimeFormat('da-DK', { month: 'long', year: 'numeric' })
          .format(new Date(year, month - 1, 1)),
      ),
      shortLabel,
      year,
      month,
    })
    cursor = new Date(year, month, 1)
  }

  return columns
}

function buildEntryMap(entries: CalendarEntryDto[]): EntryMap {
  const map: EntryMap = new Map()
  for (const entry of entries) {
    const cursor = parseIsoDate(entry.from)
    const end = parseIsoDate(entry.to)
    while (cursor <= end) {
      const key = toIsoDate(cursor)
      const existing = map.get(key) ?? []
      existing.push(entry)
      map.set(key, existing)
      cursor.setDate(cursor.getDate() + 1)
    }
  }
  return map
}

function isWorkingDay(key: string, days: DayMap): boolean {
  const registered = days.get(key)
  if (registered) {
    return registered.type === 'Working'
  }
  const weekday = parseIsoDate(key).getDay()
  return weekday !== 0 && weekday !== 6
}

function dayTypeLabel(key: string, days: DayMap): string {
  const registered = days.get(key)
  if (registered) {
    switch (registered.type) {
      case 'Working':
        return 'Arbejdsdag'
      case 'PublicHoliday':
        return registered.label ?? 'Helligdag'
      case 'CompanyDayOff':
        return registered.label ?? 'Lukket'
      default:
        return registered.label ?? registered.type
    }
  }

  const weekday = parseIsoDate(key).getDay()
  return weekday === 0 || weekday === 6 ? 'Weekend' : 'Arbejdsdag'
}

function roleLabel(role: string): string {
  switch (role) {
    case ROLE_EMPLOYEE:
      return 'Medarbejder'
    case 'Accountant':
      return 'Økonomi'
    case 'SystemOwner':
      return 'Ledelse'
    default:
      return role
  }
}

function YearOverview({
  calendar,
  columns,
  approvedByDate,
  pendingByDate,
  days,
}: {
  calendar: CalendarDto
  columns: MonthColumn[]
  approvedByDate: EntryMap
  pendingByDate: EntryMap
  days: DayMap
}) {
  return (
    <section className="panel kalender-aar">
      <div className="panel-header">
        <div>
          <h2>Årsoversigt</h2>
          <p className="panel-beskrivelse">
            Godkendt ferie pr. medarbejder, grupperet efter afdeling. Hver rude er
            en dag i måneden.
          </p>
        </div>
      </div>

      <div className="kalender-aar-scroll">
        <div className="kalender-aar-grid">
          <div className="kalender-aar-header">
            <span>Medarbejder</span>
            {columns.map((column) => (
              <span key={column.key} title={column.label}>
                {column.shortLabel}
              </span>
            ))}
          </div>

          {calendar.departments.map((department) => (
            <div key={department.id} className="kalender-afdeling">
              <div className="kalender-afdeling-navn">{department.name}</div>
              {department.employees.map((employee) => (
                <div key={employee.id} className="kalender-aar-række">
                  <span className="kalender-navn">
                    {employee.firstName} {employee.lastName}
                  </span>
                  {columns.map((column) => (
                    <div
                      key={column.key}
                      className="kalender-aar-maaned"
                      title={column.label}
                    >
                      {Array.from(
                        { length: daysInMonth(column.year, column.month) },
                        (_, index) => {
                          const day = index + 1
                          const key = `${column.key}-${String(day).padStart(2, '0')}`
                          const inPeriod =
                            key >= calendar.period.from && key <= calendar.period.to
                          if (!inPeriod) {
                            return (
                              <span
                                key={key}
                                className="kalender-celle kalender-celle-udenfor"
                              />
                            )
                          }

                          const absences = approvedByDate.get(key) ?? []
                          const pending = pendingByDate.get(key) ?? []
                          const classes = ['kalender-celle']
                          if (absences.length > 0) classes.push('kalender-celle-ferie')
                          else if (pending.length > 0) classes.push('kalender-celle-afventer')
                          else if (!isWorkingDay(key, days)) classes.push('kalender-celle-lukket')

                          const titleParts = [`${day}. ${column.label}`]
                          if (absences.length > 0) {
                            titleParts.push(
                              `Ferie: ${accountLabel(absences[0].account)}`,
                            )
                          }
                          if (pending.length > 0) {
                            titleParts.push('Afventende ansøgning')
                          }
                          if (!isWorkingDay(key, days)) {
                            titleParts.push(dayTypeLabel(key, days))
                          }

                          return (
                            <span
                              key={key}
                              className={classes.join(' ')}
                              title={titleParts.join(' · ')}
                            />
                          )
                        },
                      )}
                    </div>
                  ))}
                </div>
              ))}
            </div>
          ))}
        </div>
      </div>

      <div className="kalender-forklaring">
        <span>
          <i className="kalender-farve kalender-farve-ferie" /> Godkendt ferie
        </span>
        <span>
          <i className="kalender-farve kalender-farve-afventer" /> Afventende
        </span>
        <span>
          <i className="kalender-farve kalender-farve-lukket" /> Weekend/helligdag
        </span>
      </div>
    </section>
  )
}

function MonthGrid({
  month,
  employees,
  approvedByDate,
  pendingByDate,
  days,
}: {
  month: MonthColumn
  employees: { id: string; firstName: string; lastName: string }[]
  approvedByDate: EntryMap
  pendingByDate: EntryMap
  days: DayMap
}) {
  const employeeNames = useMemo(
    () =>
      new Map(
        employees.map((employee) => [
          employee.id,
          `${employee.firstName} ${employee.lastName}`,
        ]),
      ),
    [employees],
  )

  const monthDays: MonthDay[] = Array.from(
    { length: daysInMonth(month.year, month.month) },
    (_, index) => {
      const day = index + 1
      const key = `${month.key}-${String(day).padStart(2, '0')}`
      const working = isWorkingDay(key, days)
      const absences = approvedByDate.get(key) ?? []
      const pending = pendingByDate.get(key) ?? []
      return {
        key,
        day,
        working,
        typeLabel: dayTypeLabel(key, days),
        absences,
        pending,
        present: working ? Math.max(employees.length - absences.length, 0) : null,
      }
    },
  )

  const leadingBlanks = (new Date(month.year, month.month - 1, 1).getDay() + 6) % 7

  return (
    <section className="panel kalender-maaned">
      <div className="panel-header">
        <div>
          <h2>Månedsvisning</h2>
          <p className="panel-beskrivelse">
            Fravær og tilstedeværelse pr. arbejdsdag i {month.label.toLowerCase()}.
          </p>
        </div>
      </div>

      <div className="kalender-ugedage">
        {weekdayLabels.map((label) => (
          <span key={label}>{label}</span>
        ))}
      </div>
      <div className="kalender-maaned-grid">
        {Array.from({ length: leadingBlanks }, (_, index) => (
          <span key={`tom-${index}`} className="kalender-maaned-dag tom" />
        ))}
        {monthDays.map((item) => {
          const names = item.absences.map(
            (entry) => employeeNames.get(entry.employeeId) ?? 'Ukendt',
          )
          const classes = ['kalender-maaned-dag']
          if (item.absences.length > 0) classes.push('har-ferie')
          if (item.pending.length > 0) classes.push('har-afventer')
          if (!item.working) classes.push('ikke-arbejdsdag')

          const title = [
            `${item.day}. ${month.label}`,
            item.typeLabel,
            ...(names.length > 0 ? [`Ferie: ${names.join(', ')}`] : []),
            ...(item.pending.length > 0 ? ['Afventende ansøgning'] : []),
          ].join(' · ')

          return (
            <div key={item.key} className={classes.join(' ')} title={title}>
              <strong>{item.day}</strong>
              <span className="kalender-maaned-dag-tekst">
                {item.present === null
                  ? item.typeLabel
                  : `${item.absences.length} fravær · ${item.present} til stede`}
              </span>
            </div>
          )
        })}
      </div>
    </section>
  )
}

export function CalendarPage() {
  const { user, logout } = useAuth()
  const currentYear = new Date().getFullYear()
  const [mode, setMode] = useState<CalendarMode>('HolidayYear')
  const [year, setYear] = useState(currentYear)
  const [calendar, setCalendar] = useState<CalendarDto | null>(null)
  const [selectedMonthKey, setSelectedMonthKey] = useState('')
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  const load = useCallback(async () => {
    setLoading(true)
    setCalendar(null)
    try {
      const data = await holidayCalcApi.calendar(year, mode)
      setCalendar(data)
      setError('')
    } catch (loadError: unknown) {
      setError(
        loadError instanceof Error
          ? loadError.message
          : 'Kalenderen kunne ikke indlæses.',
      )
    } finally {
      setLoading(false)
    }
  }, [year, mode])

  useEffect(() => {
    const timer = window.setTimeout(() => {
      void load()
    }, 0)
    return () => window.clearTimeout(timer)
  }, [load])

  const columns = useMemo(
    () => (calendar ? monthColumns(calendar) : []),
    [calendar],
  )

  const employees = useMemo(
    () => calendar?.departments.flatMap((department) => department.employees) ?? [],
    [calendar],
  )
  const approvedByDate = useMemo(
    () => buildEntryMap(calendar?.approved ?? []),
    [calendar],
  )
  const pendingByDate = useMemo(
    () => buildEntryMap(calendar?.pending ?? []),
    [calendar],
  )
  const days = useMemo<DayMap>(
    () =>
      new Map(
        (calendar?.days ?? []).map((day) => [day.date, day]),
      ),
    [calendar],
  )
  const employeeNames = useMemo(
    () =>
      new Map(
        employees.map((employee) => [
          employee.id,
          `${employee.firstName} ${employee.lastName}`,
        ]),
      ),
    [employees],
  )

  const selectedMonth =
    columns.find((column) => column.key === selectedMonthKey) ?? columns[0]

  if (loading) {
    return <div className="besked">Indlæser kalender…</div>
  }

  return (
    <div className="app-skall">
      <header className="topbar">
        <div className="brand">
          <span className="brand-mærke">Bo</span>
          <div>
            <p className="brand-navn">BoHolidayCalc</p>
            <p className="brand-under">Ferie med overblik</p>
          </div>
        </div>
        <nav className="topnav">
          <Link className="topnav-link" to={homeForRole(user?.role ?? '')}>
            Oversigt
          </Link>
          <span className="topnav-rolle">{roleLabel(user?.role ?? '')}</span>
          <span className="topnav-bruger">{user?.displayName}</span>
          <button type="button" className="knap knap-secondary" onClick={logout}>
            Log ud
          </button>
        </nav>
      </header>

      <main className="indhold">
        <div className="sidehoved">
          <div>
            <p className="overline">Business Esbjerg</p>
            <h1>Teamkalender</h1>
            <p className="undertekst">
              Se kollegers godkendte ferie. Saldi er altid private.
            </p>
          </div>
          <div className="kalender-valg">
            <label>
              <span>Periode</span>
              <select
                value={mode}
                onChange={(event) => setMode(event.target.value as CalendarMode)}
              >
                <option value="HolidayYear">Ferieår (sep.–aug.)</option>
                <option value="CalendarYear">Kalenderår</option>
              </select>
            </label>
            <label>
              <span>År</span>
              <input
                type="number"
                min={2000}
                max={2100}
                value={year}
                onChange={(event) => {
                  if (event.target.value === '') return
                  const next = Number(event.target.value)
                  if (Number.isFinite(next)) setYear(next)
                }}
              />
            </label>
          </div>
        </div>

        {error && <p className="fejl">{error}</p>}

        {calendar && (
          <>
            {calendar.departments.length === 0 ? (
              <p className="tom-liste">Ingen aktive medarbejdere at vise.</p>
            ) : (
              <>
                <p className="kalender-periode">
                  Valgt periode: <strong>{calendar.period.label}</strong> (
                  {formatDate(calendar.period.from)} –{' '}
                  {formatDate(calendar.period.to)})
                </p>

                <YearOverview
                  calendar={calendar}
                  columns={columns}
                  approvedByDate={approvedByDate}
                  pendingByDate={pendingByDate}
                  days={days}
                />

                <div className="kalender-maaned-valg">
                  <label>
                    <span>Måned</span>
                    <select
                      value={selectedMonth?.key ?? ''}
                      onChange={(event) => setSelectedMonthKey(event.target.value)}
                    >
                      {columns.map((column) => (
                        <option key={column.key} value={column.key}>
                          {column.label}
                        </option>
                      ))}
                    </select>
                  </label>
                </div>

                {selectedMonth && (
                  <MonthGrid
                    month={selectedMonth}
                    employees={employees}
                    approvedByDate={approvedByDate}
                    pendingByDate={pendingByDate}
                    days={days}
                  />
                )}

                {calendar.pending.length > 0 && (
                  <section className="panel kalender-afventende">
                    <div className="panel-header">
                      <div>
                        <h2>Afventende ansøgninger</h2>
                        <p className="panel-beskrivelse">
                          Vises kun for økonomi og ledelse.
                        </p>
                      </div>
                    </div>
                    <ul className="kalender-afventer-liste">
                      {calendar.pending.map((entry) => (
                        <li key={entry.requestId}>
                          <strong>
                            {employeeNames.get(entry.employeeId) ?? 'Ukendt'}
                          </strong>
                          <span>
                            {formatDate(entry.from)} – {formatDate(entry.to)} ·{' '}
                            {accountLabel(entry.account)}
                          </span>
                        </li>
                      ))}
                    </ul>
                  </section>
                )}
              </>
            )}
          </>
        )}
      </main>
    </div>
  )
}
