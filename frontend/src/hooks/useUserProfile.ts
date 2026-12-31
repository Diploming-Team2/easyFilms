import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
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

export interface UpdateProfileRequest {
  displayName?: string
  userName?: string
  profilePictureUrl?: string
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

export function useUpdateProfile() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (data: UpdateProfileRequest) => {
      const response = await api.put<ProfileDto>('/Profile', data)
      return response.data
    },
    onSuccess: (updatedProfile) => {
      queryClient.setQueryData(['profile'], updatedProfile)
      queryClient.invalidateQueries({ queryKey: ['profile'] })
    },
  })
}

export function useDeleteAccount() {
  const queryClient = useQueryClient()
  const logout = useAuthStore((state) => state.logout)

  return useMutation({
    mutationFn: async (confirmation: string) => {
      await api.delete('/Profile', { data: { confirmation } })
    },
    onSuccess: () => {
      logout()
      queryClient.clear()
    },
  })
}
