import { useCallback, useEffect, useState } from 'react'
import { holidayCalcApi } from '../api/client'
import { AppHeader } from '../components/AppHeader'
import { useAuth } from '../auth/useAuth'
import type { CreateUserRequest, UserDto } from '../types'
import { roleLabel } from '../utils/format'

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
  const { user: currentUser } = useAuth()
  const [users, setUsers] = useState<UserDto[]>([])
  const [form, setForm] = useState<CreateUserRequest>(EMPTY_FORM)
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [deletingId, setDeletingId] = useState<string | null>(null)
  const [error, setError] = useState('')
  const [message, setMessage] = useState('')

  const load = useCallback(async () => {
    const userList = await holidayCalcApi.users()
    setUsers(userList)
  }, [])

  useEffect(() => {
    let active = true
    async function run() {
      try {
        const userList = await holidayCalcApi.users()
        if (!active) return
        setUsers(userList)
        setError('')
      } catch (loadError: unknown) {
        if (!active) return
        setError(errorMessage(loadError, 'Brugere kunne ikke indlæses.'))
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
        employeeId: null,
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

  async function handleDelete(user: UserDto) {
    if (user.id === currentUser?.id) {
      setError('Du kan ikke slette din egen bruger.')
      return
    }
    const ok = window.confirm(`Slet brugeren ${user.displayName} (${user.email})?`)
    if (!ok) return

    setDeletingId(user.id)
    setError('')
    setMessage('')
    try {
      await holidayCalcApi.deleteUser(user.id)
      setMessage(`Bruger slettet: ${user.email}`)
      await load()
    } catch (deleteError: unknown) {
      setError(errorMessage(deleteError, 'Brugeren kunne ikke slettes.'))
    } finally {
      setDeletingId(null)
    }
  }

  return (
    <div className="side">
      <AppHeader />
      <main className="indhold indhold-bred">
        <section className="panel">
          <p className="panel-label">Admin</p>
          <h1 className="panel-titel">Brugere</h1>
          <p className="panel-tekst">Systemejeren kan oprette og slette login-brugere her.</p>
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
              <button className="knap" type="submit" disabled={saving}>
                {saving ? 'Opretter...' : 'Opret bruger'}
              </button>
            </form>
          </section>

          <section className="panel">
            <h2 className="panel-titel panel-titel-lille">Eksisterende brugere</h2>
            {loading ? (
              <p className="panel-tekst">Indlæser...</p>
            ) : users.length === 0 ? (
              <p className="panel-tekst">Ingen brugere fundet.</p>
            ) : (
              <div className="tabel-wrap">
                <table className="tabel brugere-tabel">
                  <thead>
                    <tr>
                      <th>Navn</th>
                      <th>Email</th>
                      <th>Rolle</th>
                      <th className="tabel-hoejre">Handling</th>
                    </tr>
                  </thead>
                  <tbody>
                    {users.map((user) => {
                      const isSelf = user.id === currentUser?.id
                      return (
                        <tr key={user.id}>
                          <td>
                            <div className="bruger-navn">{user.displayName}</div>
                          </td>
                          <td className="bruger-email">{user.email}</td>
                          <td>
                            <span className="bruger-rolle">{roleLabel(user.role)}</span>
                          </td>
                          <td className="tabel-hoejre">
                            <button
                              type="button"
                              className="knap knap-lille knap-fare"
                              onClick={() => void handleDelete(user)}
                              disabled={isSelf || deletingId === user.id}
                              title={isSelf ? 'Du kan ikke slette din egen bruger' : 'Slet bruger'}
                            >
                              {deletingId === user.id ? 'Sletter...' : 'Slet'}
                            </button>
                          </td>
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
