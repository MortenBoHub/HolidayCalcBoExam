import { NavLink } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import { ROLE_EMPLOYEE, ROLE_OWNER } from '../auth/roles'
import { roleLabel } from '../utils/format'

export function AppHeader() {
  const { user, logout } = useAuth()
  const manager = user?.role !== ROLE_EMPLOYEE
  const owner = user?.role === ROLE_OWNER

  return (
    <header className="topbar">
      <div className="brand">
        <span className="brand-mærke">Bo</span>
        <div>
          <p className="brand-navn">BoHolidayCalc</p>
          <p className="brand-under">Ferie med overblik</p>
        </div>
      </div>

      <nav className="topnav">
        <NavLink
          to={manager ? '/overblik' : '/min-ferie'}
          className={({ isActive }) =>
            isActive ? 'topnav-link topnav-link-aktiv' : 'topnav-link'
          }
        >
          {manager ? 'Overblik' : 'Min ferie'}
        </NavLink>
        <NavLink
          to="/kalender"
          className={({ isActive }) =>
            isActive ? 'topnav-link topnav-link-aktiv' : 'topnav-link'
          }
        >
          Kalender
        </NavLink>
        {manager && (
          <NavLink
            to="/indbakke"
            className={({ isActive }) =>
              isActive ? 'topnav-link topnav-link-aktiv' : 'topnav-link'
            }
          >
            Indbakke
          </NavLink>
        )}
        {owner && (
          <NavLink
            to="/admin/brugere"
            className={({ isActive }) =>
              isActive ? 'topnav-link topnav-link-aktiv' : 'topnav-link'
            }
          >
            Opret bruger
          </NavLink>
        )}
        <span className="topnav-rolle">{roleLabel(user?.role ?? '')}</span>
        <span className="topnav-bruger">{user?.displayName}</span>
        <button type="button" className="knap knap-secondary" onClick={logout}>
          Log ud
        </button>
      </nav>
    </header>
  )
}
