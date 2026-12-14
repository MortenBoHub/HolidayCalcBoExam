import { createContext } from 'react'
import type { UserDto } from '../types'

export interface AuthContextValue {
  user: UserDto | null
  token: string | null
  loading: boolean
  login: (email: string, password: string) => Promise<UserDto>
  logout: () => void
}

export const AuthContext = createContext<AuthContextValue | null>(null)
