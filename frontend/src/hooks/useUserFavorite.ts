import { useQuery } from '@tanstack/react-query'
import { api } from '../lib/axios'
import { useAuthStore } from '../stores/useAuthStore'

interface FavoriteDto {
  title: string
  posterUrl?: string
}

export function useFavorite() {
  const token = useAuthStore((state) => state.token)

  return useQuery({
    queryKey: ['favorite'],
    queryFn: async () => {
      const response = await api.get<FavoriteDto>('/favorite')
      return response.data
    },
    enabled: Boolean(token),
  })
}