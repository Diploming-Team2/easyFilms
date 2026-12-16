import { useMutation } from '@tanstack/react-query'
import { api } from '../lib/axios'
import { useAuthStore } from '../stores/useAuthStore'
import type { AuthResponse } from '../types/auth.types'

interface RegisterRequest {
  email: string
  password: string
}

interface LoginRequest {
  email: string
  password: string
  rememberMe: boolean
}

interface GoogleLoginRequest {
  code: string
  rememberMe: boolean
}

interface ResetPasswordRequest {
  email: string
  token: string
  newPassword: string
}

export function useRegister() {
  const setAuth = useAuthStore((state) => state.setAuth)

  return useMutation({
    mutationFn: async (data: RegisterRequest) => {
      const response = await api.post<AuthResponse>('/auth/register', data)
      return response.data
    },
    onSuccess: (auth) => setAuth(auth, false),
  })
}

export function useLogin() {
  const setAuth = useAuthStore((state) => state.setAuth)

  return useMutation({
    mutationFn: async (data: LoginRequest) => {
      const response = await api.post<AuthResponse>('/auth/login', data)
      return response.data
    },
    onSuccess: (auth, data) => setAuth(auth, data.rememberMe),
  })
}

export function useGoogleLogin() {
  const setAuth = useAuthStore((state) => state.setAuth)

  return useMutation({
    mutationFn: async (data: GoogleLoginRequest) => {
      const response = await api.post<AuthResponse>('/auth/google', data)
      return response.data
    },
    onSuccess: (auth, data) => setAuth(auth, data.rememberMe),
  })
}

export function useForgotPassword() {
  return useMutation({
    mutationFn: (email: string) => api.post('/auth/forgot-password', { email }),
  })
}

export function useResetPassword() {
  return useMutation({
    mutationFn: (data: ResetPasswordRequest) => api.post('/auth/reset-password', data),
  })
}
