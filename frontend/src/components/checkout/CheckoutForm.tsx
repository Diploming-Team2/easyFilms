import { zodResolver } from '@hookform/resolvers/zod'
import { FormProvider, useForm } from 'react-hook-form'
import { Link } from 'react-router'
import type { z } from 'zod'
import { usePurchaseSubscription } from '@/hooks/useSubscription'
import { formatPrice, type PeriodMonths, type Plan } from '@/lib/plans'
import { cardSchema } from '@/lib/validations'
import type { Subscription } from '@/types/subscription.types'
import CardFields from './CardFields'
import { stepClass, stepTitleClass } from './checkoutStyles'
import OrderPlan from './OrderPlan'
import PaymentMethods from './PaymentMethods'
import PromoCode from './PromoCode'

interface CheckoutFormProps {
  plan: Plan
  period: PeriodMonths
  onPaid: (subscription: Subscription) => void
}

function CheckoutForm({ plan, period, onPaid }: CheckoutFormProps) {
  const purchase = usePurchaseSubscription()
  const form = useForm<z.infer<typeof cardSchema>>({
    resolver: zodResolver(cardSchema),
    defaultValues: { cardNumber: '', expiry: '', cvv: '', cardHolder: '' },
  })

  const fullPrice = plan.monthlyPrice[1] * period
  const total = plan.monthlyPrice[period] * period

  const handlePay = () => purchase.mutate({ plan: plan.id, periodMonths: period }, { onSuccess: onPaid })

  return (
    <FormProvider {...form}>
      <form onSubmit={form.handleSubmit(handlePay)} noValidate className="mt-5 lg:mt-[30px] lg:flex lg:items-start lg:gap-10">
        <div className="rounded-[14px] border border-line bg-surface px-[15px] pt-[15px] pb-[15px] lg:hidden">
          <OrderPlan plan={plan} period={period} />
        </div>

        <div className="min-w-0 lg:flex-1">
          <section className={`${stepClass} lg:mt-0 lg:pb-[19px]`}>
            <h2 className={stepTitleClass}>1. Спосіб оплати</h2>
            <PaymentMethods />
          </section>
          <section className={`${stepClass} lg:mt-6 lg:pb-[51px]`}>
            <h2 className={stepTitleClass}>2. Дані картки</h2>
            <CardFields />
            <p className="mt-3.5 text-[13px] leading-5 text-fg-secondary lg:mt-8 lg:text-sm">
              Це навчальна оплата: гроші не списуються, дані картки не зберігаються.
            </p>
          </section>
          <section className={`${stepClass} lg:mt-6 lg:pb-[37px]`}>
            <h2 className={stepTitleClass}>3. Промокод</h2>
            <PromoCode />
          </section>
        </div>

        <aside className="mt-6 border-t border-line pt-[13px] lg:mt-0 lg:w-[460px] lg:shrink-0 lg:rounded-xl lg:border lg:bg-surface lg:px-[27px] lg:pt-[23px] lg:pb-[5px]">
          <div className="hidden lg:block">
            <h2 className="mb-[30px] text-lg leading-[22px] font-bold">Ваше замовлення</h2>
            <OrderPlan plan={plan} period={period} />
            <dl className="mt-[29px] space-y-[15px] border-y border-line pt-[19px] pb-[23px] text-sm leading-[17px]">
              <div className="flex justify-between">
                <dt className="text-fg-subtle">Підписка</dt>
                <dd>{formatPrice(fullPrice)}</dd>
              </div>
              <div className="flex justify-between">
                <dt className="text-fg-subtle">Знижка</dt>
                <dd>{formatPrice(total - fullPrice)}</dd>
              </div>
            </dl>
          </div>
          <p className="flex items-center justify-between text-[15px] font-bold lg:mt-[15px] lg:text-base">
            До сплати сьогодні
            <span className="text-[22px] leading-[27px] text-accent">{formatPrice(total)}</span>
          </p>
          {purchase.isError && (
            <p role="alert" className="mt-3 text-sm text-danger">
              Не вдалося оформити підписку. Спробуйте ще раз.
            </p>
          )}
          <button
            type="submit"
            disabled={purchase.isPending}
            className="mt-[27px] h-[52px] w-full rounded-[10px] bg-accent text-[15px] font-bold text-on-accent hover:brightness-110 disabled:opacity-60 lg:h-12 lg:rounded-lg"
          >
            {purchase.isPending ? 'Оформлюємо…' : 'Сплатити'}
          </button>
          <p className="mt-3.5 text-xs leading-[1.5] text-fg-subtle lg:mt-3">
            Натискаючи «Сплатити», ви погоджуєтеся з{' '}
            <Link to="/terms" className="hover:text-fg">
              Умовами використання
            </Link>{' '}
            та{' '}
            <Link to="/privacy" className="hover:text-fg">
              Політикою конфіденційності
            </Link>
            .
          </p>
        </aside>
      </form>
    </FormProvider>
  )
}

export default CheckoutForm
