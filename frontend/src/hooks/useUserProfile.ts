import { useQuery } from '@tanstack/react-query'
import { api } from '../lib/axios'
import { useAuthStore } from '../stores/useAuthStore'

interface ProfileDto {
  userName: string
  displayName?: string
  email: string
  ProfilePictureUrl?: string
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
