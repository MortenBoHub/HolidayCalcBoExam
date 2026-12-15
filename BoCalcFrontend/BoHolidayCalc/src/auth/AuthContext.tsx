import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import {
  clearToken,
  getToken,
  holidayCalcApi,
  setToken,
} from '../api/client'
import type { UserDto } from '../types'
import { AuthContext, type AuthContextValue } from './authStore'

export function AuthProvider({ children }: { children: ReactNode }) {
  const [token, setTokenState] = useState<string | null>(() => getToken())
  const [user, setUser] = useState<UserDto | null>(null)
  const [loading, setLoading] = useState(true)

  const logout = useCallback(() => {
    clearToken()
    setTokenState(null)
    setUser(null)
    setLoading(false)
  }, [])

  useEffect(() => {
    window.addEventListener('boholidaycalc:unauthorized', logout)
    return () => window.removeEventListener('boholidaycalc:unauthorized', logout)
  }, [logout])

  useEffect(() => {
    let cancelled = false
    const requestToken = token

    async function loadCurrentUser() {
      if (!requestToken) {
        setLoading(false)
        return
      }

      try {
        const current = await holidayCalcApi.me()
        if (!cancelled && requestToken === getToken()) {
          setUser(current)
        }
      } catch {
        // A stale validation request must not end a newer logged-in session.
        if (!cancelled && requestToken === getToken()) {
          logout()
        }
      } finally {
        if (!cancelled && requestToken === getToken()) {
          setLoading(false)
        }
      }
    }

    void loadCurrentUser()
    return () => {
      cancelled = true
    }
  }, [token, logout])

  const login = useCallback(async (email: string, password: string) => {
    const result = await holidayCalcApi.login({ email, password })
    setToken(result.token)
    setTokenState(result.token)
    setUser(result.user)
    setLoading(false)
    return result.user
  }, [])

  const value = useMemo<AuthContextValue>(
    () => ({ user, token, loading, login, logout }),
    [user, token, loading, login, logout],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
