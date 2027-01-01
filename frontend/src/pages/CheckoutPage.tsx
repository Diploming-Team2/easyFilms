import { useState } from 'react'
import { Navigate, useLocation, useSearchParams } from 'react-router'
import CheckoutForm from '@/components/checkout/CheckoutForm'
import Breadcrumbs from '@/components/ui/Breadcrumbs'
import { EmptyState } from '@/components/ui/EmptyState'
import { findPlan, type PeriodMonths } from '@/lib/plans'
import { useAuthStore } from '@/stores/useAuthStore'
import type { Subscription } from '@/types/subscription.types'
import { formatDate } from '@/utils/formatDate'

const periods: PeriodMonths[] = [1, 3, 12]

function CheckoutPage() {
  const token = useAuthStore((state) => state.token)
  const location = useLocation()
  const [searchParams] = useSearchParams()
  const [paid, setPaid] = useState<Subscription | null>(null)

  const plan = findPlan(searchParams.get('plan'))
  const period = periods.find((months) => String(months) === searchParams.get('period'))

  if (!plan || !period) {
    return <Navigate to="/plans" replace />
  }

  if (!token) {
    return <Navigate to="/login" state={{ from: location.pathname + location.search }} replace />
  }

  return (
    <div className="mx-auto max-w-[1440px] px-4 pt-[13px] pb-[33px] lg:px-10 lg:pt-[17px] lg:pb-[72px]">
      <div className="[&>nav]:text-xs lg:[&>nav]:text-sm">
        <Breadcrumbs items={[{ label: 'Тарифи', to: '/plans' }, { label: 'Оформлення підписки' }]} />
      </div>
      {paid ? (
        <EmptyState
          title="Підписку оформлено"
          description={`Тариф «${plan.name}» діє до ${formatDate(paid.expiresAt)}.`}
          actionLabel="Перейти до профілю"
          actionTo="/profile"
          className="mt-6"
        />
      ) : (
        <>
          <h1 className="mt-[11px] text-[26px] leading-[31px] font-bold lg:mt-[19px] lg:text-4xl lg:leading-[44px]">
            Оформлення підписки
          </h1>
          <p className="mt-[5px] text-[13px] leading-4 text-fg-subtle lg:mt-2 lg:text-[15px] lg:leading-[18px]">
            Скасувати можна будь-коли
          </p>
          <CheckoutForm plan={plan} period={period} onPaid={setPaid} />
        </>
      )}
    </div>
  )
}

export default CheckoutPage
