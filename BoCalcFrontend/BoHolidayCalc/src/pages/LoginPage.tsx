import { useEffect, useState, type FormEvent } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { ApiError } from '../api/client'
import { useAuth } from '../auth/useAuth'
import { homeForRole } from '../auth/roles'

export function LoginPage() {
  const { user, loading, login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [email, setEmail] = useState('employee@businessesbjerg.com')
  const [password, setPassword] = useState('ChangeMe123!')
  const [error, setError] = useState('')
  const [submitting, setSubmitting] = useState(false)

  const from = (location.state as { from?: string } | null)?.from

  useEffect(() => {
    if (user) {
      navigate(from ?? homeForRole(user.role), { replace: true })
    }
  }, [user, from, navigate])

  if (loading) {
    return <div className="besked">Indlæser…</div>
  }

  if (user) {
    return <Navigate to={from ?? homeForRole(user.role)} replace />
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setSubmitting(true)
    setError('')

    try {
      const loggedIn = await login(email, password)
      navigate(from ?? homeForRole(loggedIn.role), { replace: true })
    } catch (loginError: unknown) {
      if (loginError instanceof ApiError && loginError.status === 401) {
        setError('Forkert e-mail eller adgangskode.')
      } else {
        setError(
          loginError instanceof Error
            ? loginError.message
            : 'Login kunne ikke gennemføres.',
        )
      }
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <main className="login-side">
      <section className="login-kort">
        <p className="login-overline">Business Esbjerg</p>
        <h1>Log ind</h1>
        <p className="login-intro">
          Se din feriesaldo og send ferieansøgninger.
        </p>

        <form className="formular" onSubmit={handleSubmit}>
          <label>
            <span>Arbejds-e-mail</span>
            <input
              type="email"
              value={email}
              onChange={(event) => setEmail(event.target.value)}
              autoComplete="username"
              required
            />
          </label>
          <label>
            <span>Adgangskode</span>
            <input
              type="password"
              value={password}
              onChange={(event) => setPassword(event.target.value)}
              autoComplete="current-password"
              required
            />
          </label>

          {error && <p className="fejl">{error}</p>}

          <button type="submit" className="knap knap-primaer" disabled={submitting}>
            {submitting ? 'Logger ind…' : 'Log ind'}
          </button>
        </form>

        <div className="demo-bokse">
          <p className="demo-overskrift">Demo – klik for at udfylde</p>
          <div className="demo-knapper">
            <button
              type="button"
              onClick={() => {
                setEmail('employee@businessesbjerg.com')
                setPassword('ChangeMe123!')
              }}
            >
              Medarbejder
            </button>
            <button
              type="button"
              onClick={() => {
                setEmail('accountant@businessesbjerg.com')
                setPassword('ChangeMe123!')
              }}
            >
              Økonomi
            </button>
            <button
              type="button"
              onClick={() => {
                setEmail('owner@businessesbjerg.com')
                setPassword('ChangeMe123!')
              }}
            >
              Ledelse
            </button>
          </div>
        </div>
      </section>
    </main>
  )
}
