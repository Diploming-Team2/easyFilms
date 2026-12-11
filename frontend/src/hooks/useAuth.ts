import { useMutation } from '@tanstack/react-query'
import { api } from '../lib/axios'
import { useAuthStore } from '../stores/useAuthStore'
import type { AuthResponse } from '../types/auth.types'

interface RegisterRequest {
  email: string
  password: string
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
