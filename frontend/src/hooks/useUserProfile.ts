import { useQuery } from '@tanstack/react-query'
import { api } from '../lib/axios'
import { useAuthStore } from '../stores/useAuthStore'

export interface ProfileDto {
  id: string
  userName: string | null
  displayName: string | null
  email: string | null
  emailConfirmed: boolean
  profilePictureUrl: string | null
  addedAt: string
  privilege: string
  hasPassword: boolean
}

export function useProfile() {
  const token = useAuthStore((state) => state.token)

  return useQuery({
    queryKey: ['profile'],
    queryFn: async () => {
      const response = await api.get<ProfileDto>('/Profile')
      return response.data
    },
    enabled: Boolean(token),
  })
}
