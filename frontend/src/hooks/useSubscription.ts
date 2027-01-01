import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from '@/lib/axios'
import { useAuthStore } from '@/stores/useAuthStore'
import type { PurchaseSubscriptionRequest, Subscription } from '@/types/subscription.types'

export function useSubscription() {
  const token = useAuthStore((state) => state.token)

  return useQuery({
    queryKey: ['subscription', token],
    queryFn: async () => {
      const { data } = await api.get<Subscription | ''>('/Subscriptions/my')
      return data || null
    },
    enabled: Boolean(token),
  })
}

export function usePurchaseSubscription() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async (request: PurchaseSubscriptionRequest) => {
      const { data } = await api.post<Subscription>('/Subscriptions', request)
      return data
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['subscription'] }),
  })
}

export function useCancelSubscription() {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: async () => {
      await api.post('/Subscriptions/my/cancel')
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['subscription'] }),
  })
}
