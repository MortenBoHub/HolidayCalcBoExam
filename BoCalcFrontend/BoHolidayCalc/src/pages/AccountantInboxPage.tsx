import { useCallback, useEffect, useState } from 'react'
import { HolidayAccount } from '../api/api'
import { holidayCalcApi } from '../api/client'
import { AppHeader } from '../components/AppHeader'
import { useAuth } from '../auth/useAuth'
import { BalanceCard } from '../components/BalanceCard'
import { LedgerTable } from '../components/LedgerTable'
import { RequestList } from '../components/RequestList'
import { ScheduleChangeForm } from '../components/ScheduleChangeForm'
import { TransferList } from '../components/TransferList'
import type {
  BalanceDto,
  DepartmentDto,
  EmployeeDto,
  HolidayRequestDto,
  InboxRequestDto,
  LedgerEntryDto,
  UserDto,
} from '../types'
import {
  accountLabel,
  employeeName,
  formatDecimal,
  formatPeriod,
  statusClass,
  statusLabel,
} from '../utils/format'

function sumHours(
  balance: BalanceDto | null,
  account: HolidayAccount,
): number {
  if (!balance) {
    return 0
  }

  return balance.lots
    .filter((lot) => lot.account === account)
    .reduce((total, lot) => total + lot.remainingHours, 0)
}

function errorMessage(error: unknown, fallback: string): string {
  return error instanceof Error ? error.message : fallback
}

export function AccountantInboxPage() {
  const { user: currentUser } = useAuth()
  const [users, setUsers] = useState<UserDto[]>([])
  const [employees, setEmployees] = useState<EmployeeDto[]>([])
  const [departments, setDepartments] = useState<DepartmentDto[]>([])
  const [inbox, setInbox] = useState<InboxRequestDto[]>([])
  const [selectedEmployeeId, setSelectedEmployeeId] = useState<string | null>(
    null,
  )
  const [balance, setBalance] = useState<BalanceDto | null>(null)
  const [requests, setRequests] = useState<HolidayRequestDto[]>([])
  const [ledger, setLedger] = useState<LedgerEntryDto[]>([])
  const [loading, setLoading] = useState(true)
  const [detailLoading, setDetailLoading] = useState(false)
  const [error, setError] = useState('')
  const [busyId, setBusyId] = useState<string | null>(null)
  const [scheduleBusy, setScheduleBusy] = useState(false)
  const [deletingUserId, setDeletingUserId] = useState<string | null>(null)
  const [pendingTransfers, setPendingTransfers] = useState<import('../types').TransferRequestDto[]>([])

  const loadAll = useCallback(async () => {
    try {
      const isOwner = currentUser?.role === 'SystemOwner'
      const [employeeList, departmentList, userList] = await Promise.all([
        holidayCalcApi.employees(),
        holidayCalcApi.departments(),
        isOwner ? holidayCalcApi.users() : Promise.resolve([] as UserDto[]),
      ])
      setEmployees(employeeList)
      setDepartments(departmentList)
      setUsers(userList)
      const transfers = await holidayCalcApi.pendingTransfers()
      setPendingTransfers(transfers)

      const activeEmployees = employeeList.filter((employee) => employee.isActive)
      const requestLists = await Promise.all(
        activeEmployees.map((employee) =>
          holidayCalcApi.employeeRequests(employee.id),
        ),
      )
      const employeeById = new Map(employeeList.map((employee) => [employee.id, employee]))
      const departmentNameById = new Map(
        departmentList.map((department) => [department.id, department.name]),
      )

      const pending = requestLists
        .flat()
        .filter(
          (request) =>
            request.status === 'Pending' ||
            request.status === 'CancellationPending',
        )
        .map((request) => {
          const employee = employeeById.get(request.employeeId)
          return {
            ...request,
            employeeName: employeeName(employee),
            departmentName: employee
              ? (departmentNameById.get(employee.departmentId) ?? '—')
              : '—',
          }
        })
        .sort((left, right) => right.createdAt.localeCompare(left.createdAt))

      setInbox(pending)
      setSelectedEmployeeId((current) => current ?? activeEmployees[0]?.id ?? null)
      setError('')
    } catch (loadError: unknown) {
      setError(errorMessage(loadError, 'Indbakken kunne ikke indlæses.'))
    } finally {
      setLoading(false)
    }
  }, [currentUser])

  const loadDetails = useCallback(async (employeeId: string) => {
    setDetailLoading(true)
    try {
      const [currentBalance, currentRequests, currentLedger] = await Promise.all([
        holidayCalcApi.employeeBalance(employeeId),
        holidayCalcApi.employeeRequests(employeeId),
        holidayCalcApi.employeeLedger(employeeId),
      ])
      setBalance(currentBalance)
      setRequests(currentRequests)
      setLedger(currentLedger)
      setError('')
    } catch (detailError: unknown) {
      setError(errorMessage(detailError, 'Medarbejderens oplysninger kunne ikke indlæses.'))
    } finally {
      setDetailLoading(false)
    }
  }, [])

  useEffect(() => {
    const timer = window.setTimeout(() => {
      void loadAll()
    }, 0)
    return () => window.clearTimeout(timer)
  }, [loadAll])

  useEffect(() => {
    if (!selectedEmployeeId) {
      return
    }

    const timer = window.setTimeout(() => {
      void loadDetails(selectedEmployeeId)
    }, 0)
    return () => window.clearTimeout(timer)
  }, [selectedEmployeeId, loadDetails])

  async function handleDeleteUser(user: UserDto) {
    if (user.id === currentUser?.id) {
      setError('Du kan ikke slette din egen bruger.')
      return
    }
    if (!window.confirm(`Slet brugeren ${user.displayName} (${user.email})?`)) {
      return
    }
    setDeletingUserId(user.id)
    setError('')
    try {
      await holidayCalcApi.deleteUser(user.id)
      if (selectedEmployeeId === user.employeeId) {
        setSelectedEmployeeId(null)
      }
      await loadAll()
    } catch (deleteError: unknown) {
      setError(errorMessage(deleteError, 'Brugeren kunne ikke slettes.'))
    } finally {
      setDeletingUserId(null)
    }
  }

  async function handleScheduleChange(input: import('../types').WorkScheduleInput) {
    if (!selectedEmployeeId) {
      return
    }
    setScheduleBusy(true)
    try {
      await holidayCalcApi.createEmployeeSchedule(selectedEmployeeId, input)
      await loadDetails(selectedEmployeeId)
      await loadAll()
      setError('')
    } catch (scheduleError: unknown) {
      setError(errorMessage(scheduleError, 'Arbejdsplanen kunne ikke opdateres.'))
    } finally {
      setScheduleBusy(false)
    }
  }

  async function handleTransferDecision(id: string, approve: boolean) {
    setBusyId(id)
    setError('')
    try {
      const note = approve ? 'Overførsel godkendt fra indbakken' : 'Overførsel afvist fra indbakken'
      if (approve) await holidayCalcApi.approveTransfer(id, { note })
      else await holidayCalcApi.rejectTransfer(id, { note })
      await loadAll()
      if (selectedEmployeeId) await loadDetails(selectedEmployeeId)
    } catch (decisionError: unknown) {
      setError(errorMessage(decisionError, 'Overførselsbeslutningen kunne ikke gemmes.'))
    } finally {
      setBusyId(null)
    }
  }

  async function handleDecide(
    request: HolidayRequestDto,
    approve: boolean,
  ) {
    setBusyId(request.id)
    setError('')

    try {
      const isCancellation = request.status === 'CancellationPending'
      const note = isCancellation
        ? approve
          ? 'Annullering godkendt fra indbakken'
          : 'Annullering afvist fra indbakken'
        : approve
          ? 'Godkendt fra indbakken'
          : 'Afvist fra indbakken'

      if (isCancellation) {
        if (approve) {
          await holidayCalcApi.approveCancellation(request.id, { note })
        } else {
          await holidayCalcApi.rejectCancellation(request.id, { note })
        }
      } else if (approve) {
        await holidayCalcApi.approve(request.id, { note })
      } else {
        await holidayCalcApi.reject(request.id, { note })
      }
      setSelectedEmployeeId(request.employeeId)
      await Promise.all([loadAll(), loadDetails(request.employeeId)])
    } catch (decisionError: unknown) {
      setError(errorMessage(decisionError, 'Beslutningen kunne ikke gemmes.'))
    } finally {
      setBusyId(null)
    }
  }

  if (loading) {
    return <div className="besked">Indlæser indbakke…</div>
  }

  const selectedEmployee = employees.find(
    (employee) => employee.id === selectedEmployeeId,
  )
  const selectedDepartment = departments.find(
    (department) => department.id === selectedEmployee?.departmentId,
  )
  const weeksHours = sumHours(balance, HolidayAccount.Weeks1To5)
  const week6Hours = sumHours(balance, HolidayAccount.Week6)

  return (
    <div className="app-skall">
      <AppHeader />

      <main className="indhold">
        <div className="sidehoved">
          <div>
            <p className="overline">Business Esbjerg</p>
            <h1>Godkendelsesindbakke</h1>
            <p className="undertekst">
              Se afventende ferieansøgninger og annulleringer, og træf beslutning.
            </p>
          </div>
        </div>

        {error && <p className="fejl">{error}</p>}

        <div className="inbox-ruder">
          <section className="panel inbox-rude">
            <div className="panel-header">
              <div>
                <h2>Afventende ansøgninger og annulleringer</h2>
                <p className="panel-beskrivelse">
                  {inbox.length === 0
                    ? 'Der er ingen ansøgninger, der venter på beslutning.'
                    : `${inbox.length} ansøgning(er) venter på beslutning.`}
                </p>
              </div>
            </div>

            {inbox.length === 0 ? (
              <p className="tom-liste">Indbakken er tom.</p>
            ) : (
              <div className="inbox-liste">
                {inbox.map((request) => (
                  <article className="inbox-emne" key={request.id}>
                    <div className="inbox-emne-hoved">
                      <div>
                        <p className="inbox-emne-medarbejder">{request.employeeName}</p>
                        <p className="inbox-emne-detaljer">
                          {request.departmentName} · {accountLabel(request.account)}
                          {' · '}
                          {request.status === 'CancellationPending'
                            ? 'Anmodning om annullering'
                            : 'Ferieansøgning'}
                        </p>
                        <p className="inbox-emne-periode">
                          {formatPeriod(request.from, request.to)}
                        </p>
                        {request.cancellationReason && (
                          <p className="inbox-emne-begrundelse">
                            Begrundelse: {request.cancellationReason}
                          </p>
                        )}
                      </div>
                      <div className="an-soegning-tal">
                        <strong>{formatDecimal(request.costHours)}</strong>
                        <span>timer</span>
                      </div>
                      <span className={statusClass(request.status)}>
                        {statusLabel(request.status)}
                      </span>
                    </div>
                    <div className="an-soegning-handlinger">
                      <button
                        type="button"
                        className="knap knap-godkend"
                        disabled={busyId === request.id}
                        onClick={() => void handleDecide(request, true)}
                      >
                        {request.status === 'CancellationPending'
                          ? 'Godkend annullering'
                          : 'Godkend'}
                      </button>
                      <button
                        type="button"
                        className="knap knap-afvis"
                        disabled={busyId === request.id}
                        onClick={() => void handleDecide(request, false)}
                      >
                        {request.status === 'CancellationPending'
                          ? 'Afvis annullering'
                          : 'Afvis'}
                      </button>
                    </div>
                  </article>
                ))}
              </div>
            )}
          </section>
          <aside className="panel inbox-rude medarbejder-panel">
            <div className="panel-header">
              <div>
                <h2>Medarbejdere</h2>
                <p className="panel-beskrivelse">Vælg en medarbejder.</p>
              </div>
            </div>
            <div className="medarbejder-liste">
              {employees.map((employee) => {
                const active = employee.id === selectedEmployeeId
                const linkedUser = users.find(
                  (user) =>
                    user.employeeId === employee.id ||
                    user.email.toLowerCase() === employee.orgEmail.toLowerCase(),
                )
                return (
                  <div
                    key={employee.id}
                    className={
                      active
                        ? 'medarbejder-valg medarbejder-valg-aktiv'
                        : 'medarbejder-valg'
                    }
                  >
                    <button
                      type="button"
                      className="medarbejder-vaelg-knap"
                      onClick={() => setSelectedEmployeeId(employee.id)}
                    >
                      <span className="medarbejder-navn">
                        {employeeName(employee)}
                      </span>
                      <span className="medarbejder-email">{employee.orgEmail}</span>
                      {!employee.isActive && (
                        <span className="medarbejder-inaktiv">Inaktiv</span>
                      )}
                    </button>
                    {currentUser?.role === 'SystemOwner' && linkedUser && (
                      <button
                        type="button"
                        className="knap knap-lille knap-fare medarbejder-slet"
                        disabled={linkedUser.id === currentUser?.id || deletingUserId === linkedUser.id}
                        title={
                          linkedUser.id === currentUser?.id
                            ? 'Du kan ikke slette din egen bruger'
                            : 'Slet bruger'
                        }
                        onClick={() => void handleDeleteUser(linkedUser)}
                      >
                        {deletingUserId === linkedUser.id ? '...' : 'Slet'}
                      </button>
                    )}
                  </div>
                )
              })}
            </div>
          </aside>

          <section className="panel inbox-rude">
            <div className="panel-header">
              <div>
                <h2>Afventende overførsler</h2>
                <p className="panel-beskrivelse">
                  {pendingTransfers.length === 0 ? 'Ingen afventende overførselsanmodninger.' : pendingTransfers.length + ' overførsel(er) venter på beslutning.'}
                </p>
              </div>
            </div>
            <TransferList transfers={pendingTransfers} manager={true} busyId={busyId} onDecide={(id, approve) => void handleTransferDecision(id, approve)} />
          </section>

          <section className="panel inbox-rude medarbejder-detaljer">
            <div className="panel-header">
              <div>
                <h2>
                  {selectedEmployee
                    ? employeeName(selectedEmployee)
                    : 'Vælg medarbejder'}
                </h2>
                <p className="panel-beskrivelse">
                  {selectedDepartment?.name ?? '-'} · Saldo, ansøgninger og ledger
                </p>
              </div>
              {detailLoading && <span className="spinner-tekst">Indlæser…</span>}
            </div>

            {!selectedEmployee ? (
              <p className="tom-liste">Vælg en medarbejder for at se detaljer.</p>
            ) : (
              <div className="inbox-rude-indhold">
                <div className="saldo-kort saldo-kort-kompakt">
                  <BalanceCard
                    title="Uger 1–5"
                    hours={weeksHours}
                    subtitle="Aktuel saldo"
                    tone="blue"
                  />
                  <BalanceCard
                    title="6. ferieuge"
                    hours={week6Hours}
                    subtitle="Aktuel saldo"
                    tone="green"
                  />
                </div>

                <div className="detalj-sektion">
                  <h3>Ferieansøgninger</h3>
                  <RequestList
                    requests={requests}
                    manager
                    onDecide={(id, approve) => {
                      const request = requests.find((item) => item.id === id)
                      if (request) {
                        void handleDecide(request, approve)
                      }
                    }}
                    onDecideCancellation={(id, approve) => {
                      const request = requests.find((item) => item.id === id)
                      if (request) {
                        void handleDecide(request, approve)
                      }
                    }}
                    busyId={busyId}
                  />
                </div>

                <div className="detalj-sektion">
                  <h3>Arbejdsplan</h3>
                  <ScheduleChangeForm busy={scheduleBusy} onSubmit={(input) => void handleScheduleChange(input)} />
                </div>

                <div className="detalj-sektion">
                  <h3>Ledger</h3>
                  <LedgerTable entries={ledger} />
                </div>
              </div>
            )}
          </section>
        </div>
      </main>
    </div>
  )
}
