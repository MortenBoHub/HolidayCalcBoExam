import { useCallback, useEffect, useState } from 'react'
import { holidayCalcApi } from '../api/client'
import { AppHeader } from '../components/AppHeader'
import type { CreateUserRequest, EmployeeDto, UserDto } from '../types'
import { employeeName, roleLabel } from '../utils/format'

const EMPTY_FORM: CreateUserRequest = {
  email: '',
  displayName: '',
  password: '',
  role: 'Employee',
  employeeId: null,
}

function errorMessage(error: unknown, fallback: string): string {
  return error instanceof Error ? error.message : fallback
}

export function AdminUsersPage() {
  const [users, setUsers] = useState<UserDto[]>([])
  const [employees, setEmployees] = useState<EmployeeDto[]>([])
  const [form, setForm] = useState<CreateUserRequest>(EMPTY_FORM)
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [message, setMessage] = useState('')

  const load = useCallback(async () => {
    const [userList, employeeList] = await Promise.all([
      holidayCalcApi.users(),
      holidayCalcApi.employees(),
    ])
    setUsers(userList)
    setEmployees(employeeList)
  }, [])

  useEffect(() => {
    let active = true
    async function run() {
      try {
        const [userList, employeeList] = await Promise.all([
          holidayCalcApi.users(),
          holidayCalcApi.employees(),
        ])
        if (!active) return
        setUsers(userList)
        setEmployees(employeeList)
        setError('')
      } catch (loadError: unknown) {
        if (!active) return
        setError(errorMessage(loadError, 'Brugere kunne ikke indlaeses.'))
      } finally {
        if (active) setLoading(false)
      }
    }
    void run()
    return () => {
      active = false
    }
  }, [])

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setSaving(true)
    setError('')
    setMessage('')
    try {
      const payload: CreateUserRequest = {
        ...form,
        email: form.email.trim(),
        displayName: form.displayName.trim(),
        employeeId: form.employeeId || null,
      }
      const created = await holidayCalcApi.createUser(payload)
      setMessage(`Bruger oprettet: ${created.email}`)
      setForm(EMPTY_FORM)
      await load()
      setError('')
    } catch (submitError: unknown) {
      setError(errorMessage(submitError, 'Brugeren kunne ikke oprettes.'))
    } finally {
      setSaving(false)
    }
  }

  return (
    <div className="side">
      <AppHeader />
      <main className="indhold indhold-bred">
        <section className="panel">
          <p className="panel-label">Admin</p>
          <h1 className="panel-titel">Brugere</h1>
          <p className="panel-tekst">Systemejeren kan oprette login-brugere her.</p>
          {message && <p className="besked besked-ok">{message}</p>}
          {error && <p className="besked besked-fejl">{error}</p>}
        </section>

        <div className="arbejdsfelt">
          <section className="panel">
            <h2 className="panel-titel panel-titel-lille">Opret bruger</h2>
            <form className="formular" onSubmit={(event) => void handleSubmit(event)}>
              <label className="felt">
                <span>Email</span>
                <input
                  className="input"
                  type="email"
                  value={form.email}
                  onChange={(e) => setForm({ ...form, email: e.target.value })}
                  placeholder="navn@businessesbjerg.com"
                  required
                />
              </label>
              <label className="felt">
                <span>Navn</span>
                <input
                  className="input"
                  value={form.displayName}
                  onChange={(e) => setForm({ ...form, displayName: e.target.value })}
                  required
                />
              </label>
              <label className="felt">
                <span>Kodeord</span>
                <input
                  className="input"
                  type="password"
                  value={form.password}
                  onChange={(e) => setForm({ ...form, password: e.target.value })}
                  minLength={8}
                  required
                />
              </label>
              <label className="felt">
                <span>Rolle</span>
                <select
                  className="input"
                  value={form.role}
                  onChange={(e) => setForm({ ...form, role: e.target.value })}
                >
                  <option value="Employee">Medarbejder</option>
                  <option value="Accountant">Bogholder</option>
                  <option value="SystemOwner">Systemejer</option>
                </select>
              </label>
              <label className="felt">
                <span>Tilknyt medarbejder (valgfri)</span>
                <select
                  className="input"
                  value={form.employeeId ?? ''}
                  onChange={(e) => setForm({ ...form, employeeId: e.target.value || null })}
                >
                  <option value="">Ingen</option>
                  {employees.map((employee) => (
                    <option key={employee.id} value={employee.id}>
                      {employeeName(employee)} ({employee.orgEmail})
                    </option>
                  ))}
                </select>
              </label>
              <button className="knap" type="submit" disabled={saving}>
                {saving ? 'Opretter...' : 'Opret bruger'}
              </button>
            </form>
          </section>

          <section className="panel">
            <h2 className="panel-titel panel-titel-lille">Eksisterende brugere</h2>
            {loading ? (
              <p className="panel-tekst">Indlaeser...</p>
            ) : (
              <div className="tabel-wrap">
                <table className="tabel">
                  <thead>
                    <tr>
                      <th>Email</th>
                      <th>Navn</th>
                      <th>Rolle</th>
                      <th>Medarbejder</th>
                    </tr>
                  </thead>
                  <tbody>
                    {users.map((user) => {
                      const employee = employees.find((e) => e.id === user.employeeId)
                      return (
                        <tr key={user.id}>
                          <td>{user.email}</td>
                          <td>{user.displayName}</td>
                          <td>{roleLabel(user.role)}</td>
                          <td>{employee ? employeeName(employee) : '-'}</td>
                        </tr>
                      )
                    })}
                  </tbody>
                </table>
              </div>
            )}
          </section>
        </div>
      </main>
    </div>
  )
}
