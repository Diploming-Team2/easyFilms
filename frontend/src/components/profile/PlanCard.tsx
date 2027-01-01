import { useState } from 'react'
import { Link } from 'react-router'
import { useSubscription } from '@/hooks/useSubscription'
import { findPlan, formatPrice } from '@/lib/plans'
import { formatDate } from '@/utils/formatDate'
import { CancelSubscriptionModal } from './CancelSubscriptionModal'

function PlanCard() {
  const { data: subscription, isPending, isError } = useSubscription()
  const [isCancelOpen, setIsCancelOpen] = useState(false)

  if (isPending || isError) return null

  return (
    <section
      aria-label="Ваш тариф"
      className="rounded-xl border border-line bg-surface p-[15px] lg:flex lg:min-h-[148px] lg:w-[440px] lg:items-center lg:justify-between lg:py-5 lg:pr-[43px] lg:pl-[23px]"
    >
      <div>
        <p className="text-[11px] leading-[13px] text-fg-subtle lg:text-xs lg:leading-[15px]">ВАШ ТАРИФ</p>
        <h2 className="mt-[7px] text-xl leading-6 font-bold lg:mt-[9px] lg:text-[22px] lg:leading-[27px]">
          {subscription ? findPlan(subscription.plan)?.name : 'Без підписки'}
        </h2>
        {subscription && (
          <>
            <p className="mt-1.5 text-[13px] leading-4 text-fg-subtle lg:mt-[9px] lg:text-sm lg:leading-[17px]">
              {formatPrice(subscription.price / subscription.periodMonths)} / міс · до {formatDate(subscription.expiresAt)}
            </p>
            {subscription.isCancelled ? (
              <p className="mt-1.5 text-[13px] text-fg-muted">Підписку скасовано</p>
            ) : (
              <button
                type="button"
                onClick={() => setIsCancelOpen(true)}
                className="mt-1.5 text-[13px] text-fg-muted transition-colors hover:text-fg"
              >
                Скасувати підписку
              </button>
            )}
          </>
        )}
      </div>
      <Link
        to="/plans"
        className="mt-3 flex h-10 items-center justify-center rounded-lg bg-accent text-[15px] font-bold text-on-accent hover:brightness-110 lg:mt-0 lg:h-12 lg:w-[156px] lg:shrink-0"
      >
        {subscription ? 'Змінити тариф' : 'Обрати тариф'}
      </Link>
      <CancelSubscriptionModal
        open={isCancelOpen}
        onOpenChange={setIsCancelOpen}
        expiresAt={subscription?.expiresAt}
      />
    </section>
  )
}

export default PlanCard
