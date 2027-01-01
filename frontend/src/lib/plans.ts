export type PeriodMonths = 1 | 3 | 12

export type Plan = {
  id: string
  name: string
  features: string[]
  popular: boolean
  monthlyPrice: Record<PeriodMonths, number>
}

export const plans: Plan[] = [
  {
    id: 'basic',
    name: 'Базовий',
    features: ['Якість HD', '1 пристрій', 'З рекламою'],
    popular: false,
    monthlyPrice: { 1: 149, 3: 134, 12: 119 },
  },
  {
    id: 'standard',
    name: 'Стандарт',
    features: ['Якість Full HD', '2 пристрої', 'Без реклами'],
    popular: true,
    monthlyPrice: { 1: 249, 3: 224, 12: 199 },
  },
  {
    id: 'premium',
    name: 'Преміум',
    features: ['Якість 4K', '4 пристрої', 'Без реклами', 'Спільний перегляд'],
    popular: false,
    monthlyPrice: { 1: 349, 3: 314, 12: 279 },
  },
]

export function formatPrice(price: number) {
  return `${price.toLocaleString('uk-UA')} ₴`
}

export function findPlan(id: string | null | undefined) {
  return plans.find((plan) => plan.id === id?.toLowerCase())
}
