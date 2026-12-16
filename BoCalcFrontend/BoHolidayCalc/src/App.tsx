import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { AuthProvider } from './auth/AuthContext'
import { useAuth } from './auth/useAuth'
import { RequireRole } from './auth/RequireRole'
import { homeForRole, MANAGER_ROLES, ROLE_EMPLOYEE, ROLE_OWNER } from './auth/roles'
import { AccountantInboxPage } from './pages/AccountantInboxPage'
import { AdminUsersPage } from './pages/AdminUsersPage'
import { CalendarPage } from './pages/CalendarPage'
import { DashboardPage } from './pages/DashboardPage'
import { LoginPage } from './pages/LoginPage'

function RoleRedirect() {
  const { user, loading } = useAuth()

  if (loading) {
    return <div className="besked">Indlæser…</div>
  }

  return <Navigate to={user ? homeForRole(user.role) : '/login'} replace />
}

export default function App() {
  return (
    <BrowserRouter>
      <AuthProvider>
        <Routes>
          <Route path="/" element={<RoleRedirect />} />
          <Route path="/login" element={<LoginPage />} />
          <Route
            path="/min-ferie"
            element={
              <RequireRole roles={[ROLE_EMPLOYEE]}>
                <DashboardPage manager={false} />
              </RequireRole>
            }
          />
          <Route
            path="/overblik"
            element={
              <RequireRole roles={MANAGER_ROLES}>
                <DashboardPage manager />
              </RequireRole>
            }
          />
          <Route
            path="/indbakke"
            element={
              <RequireRole roles={MANAGER_ROLES}>
                <AccountantInboxPage />
              </RequireRole>
            }
          />
          <Route
            path="/kalender"
            element={
              <RequireRole roles={[ROLE_EMPLOYEE, ...MANAGER_ROLES]}>
                <CalendarPage />
              </RequireRole>
            }
          />
          <Route
            path="/admin/brugere"
            element={
              <RequireRole roles={[ROLE_OWNER]}>
                <AdminUsersPage />
              </RequireRole>
            }
          />
          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </AuthProvider>
    </BrowserRouter>
  )
}
