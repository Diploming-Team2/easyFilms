import { useQuery } from '@tanstack/react-query'
import { api } from '../lib/axios'
import { useAuthStore } from '../stores/useAuthStore'
import type { ContinueWatchingItem, MediaItem, MovieCard } from '../types/media.types'

export function useMediaList(type: string, sortBy?: 'score') {
  return useQuery({
    queryKey: ['media', type, sortBy],
    queryFn: async () => {
      const { data } = await api.get<MediaItem[]>('/Media', { params: { type, sortBy } })
      return data
    },
  })
}

export function useContinueWatching() {
  const token = useAuthStore((state) => state.token)

  return useQuery({
    queryKey: ['profile', 'continue-watching', token],
    queryFn: async () => {
      const { data } = await api.get<ContinueWatchingItem[]>('/WatchHistory')
      return data
    },
    enabled: Boolean(token),
  })
}

export function useMyList() {
  return useQuery({
    queryKey: ['profile', 'my-list'],
    queryFn: async () => {
      const { data } = await api.get<MovieCard[]>('/Favorites')
      return data
    },
  })
}
