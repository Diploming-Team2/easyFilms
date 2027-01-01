export interface Subscription {
  plan: string
  periodMonths: number
  price: number
  startedAt: string
  expiresAt: string
  isCancelled: boolean
}

export interface PurchaseSubscriptionRequest {
  plan: string
  periodMonths: number
}
