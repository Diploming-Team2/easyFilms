import { create } from 'zustand'
import type { AuthResponse, User } from '../types/auth.types'

const storageKey = 'auth'

interface AuthState {
  token: string | null
  user: User | null
  setAuth: (auth: AuthResponse, remember: boolean) => void
  logout: () => void
}

function parseAuth(value: string): AuthResponse | null {
  try {
    return JSON.parse(value)
  } catch {
    return null
  }
}

function loadSavedAuth(): AuthResponse | null {
  const saved = localStorage.getItem(storageKey) ?? sessionStorage.getItem(storageKey)
  if (!saved) {
    return null
  }

  const auth = parseAuth(saved)
  if (auth?.token && new Date(auth.expiresAt) > new Date()) {
    return auth
  }

  localStorage.removeItem(storageKey)
  sessionStorage.removeItem(storageKey)
  return null
}

const savedAuth = loadSavedAuth()

export const useAuthStore = create<AuthState>((set) => ({
  token: savedAuth?.token ?? null,
  user: savedAuth?.user ?? null,
  setAuth: (auth, remember) => {
    const storage = remember ? localStorage : sessionStorage
    storage.setItem(storageKey, JSON.stringify(auth))
    set({ token: auth.token, user: auth.user })
  },
  logout: () => {
    localStorage.removeItem(storageKey)
    sessionStorage.removeItem(storageKey)
    set({ token: null, user: null })
  },
}))
