import { useQuery } from '@tanstack/react-query'
import { api } from '../lib/axios'
import type { ContinueWatchingItem, MovieCard } from '../types/media.types'

export function useContinueWatching() {
  return useQuery({
    queryKey: ['profile', 'continue-watching'],
    queryFn: async () => {
      const { data } = await api.get<ContinueWatchingItem[]>('/WatchHistory')
      return data
    },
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
