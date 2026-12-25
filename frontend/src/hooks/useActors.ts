import { useQuery } from '@tanstack/react-query'
import { api } from '../lib/axios'
import type { Actor } from '../types/actor.types'

export function useActors() {
  return useQuery({
    queryKey: ['profile', 'actors'],
    queryFn: async () => {
      const { data } = await api.get<Actor[]>('/ActorSubscriptions')
      return data
    },
  })
}
