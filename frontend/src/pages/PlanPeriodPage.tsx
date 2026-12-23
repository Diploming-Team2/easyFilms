import { useState } from 'react'
import { Link, Navigate, useSearchParams } from 'react-router'
import { formatPrice, plans, type PeriodMonths } from '../lib/plans'

const periods: { months: PeriodMonths; title: string; badge?: string }[] = [
  { months: 1, title: '1 місяць' },
  { months: 3, title: '3 місяці', badge: 'Економія 10%' },
  { months: 12, title: '12 місяців', badge: 'Найвигідніший' },
]

function PlanPeriodPage() {
  const [searchParams] = useSearchParams()
  const [selected, setSelected] = useState<PeriodMonths>(12)
  const plan = plans.find((item) => item.id === searchParams.get('plan'))

  if (!plan) {
    return <Navigate to="/plans" replace />
  }

  return (
    <div className="mx-auto mt-10 max-w-[960px] lg:mt-[82px]">
      <h1 className="text-center text-[28px] leading-[39px] font-bold sm:text-[32px]">
        Оберіть період оплати
      </h1>
      <p className="mt-[11px] text-center text-sm leading-[17px] whitespace-pre text-fg-subtle">
        Тариф «{plan.name}»{'  ·  '}
        <Link to="/plans" className="hover:underline">
          Змінити
        </Link>
      </p>

      <fieldset className="mt-[53px] grid gap-5 md:max-w-[940px] md:grid-cols-3">
        <legend className="sr-only">Період оплати</legend>
        {periods.map((period) => {
          const isSelected = period.months === selected

          return (
            <label
              key={period.months}
              className={`relative h-[170px] cursor-pointer rounded-2xl border px-[23px] pt-[21px] has-focus-visible:outline-2 has-focus-visible:outline-offset-2 has-focus-visible:outline-accent ${
                isSelected
                  ? 'border-accent bg-accent-soft ring-1 ring-accent ring-inset'
                  : 'border-line bg-surface hover:border-line-strong'
              }`}
            >
              <input
                type="radio"
                name="period"
                value={period.months}
                checked={isSelected}
                onChange={() => setSelected(period.months)}
                className="sr-only"
              />
              <span
                className={`absolute top-[19px] right-[23px] size-5 rounded-full border-2 ${
                  isSelected ? 'border-accent bg-accent' : 'border-line'
                }`}
              />
              <span className="block text-lg leading-[22px] font-bold">{period.title}</span>
              <span className="mt-[26px] block text-[30px] leading-9 font-bold">
                {formatPrice(plan.monthlyPrice[period.months])}
                <span className="relative -top-0.5 ml-2.5 text-[13px] leading-none font-normal text-fg-subtle">/ міс</span>
              </span>
              {period.badge && (
                <span
                  className={`mt-[18px] inline-block rounded-[13px] px-3 text-xs leading-[26px] font-bold ${
                    isSelected ? 'bg-accent text-on-accent' : 'bg-accent-soft text-accent'
                  }`}
                >
                  {period.badge}
                </span>
              )}
            </label>
          )
        })}
      </fieldset>

      <div className="mt-10 flex justify-between border-t border-line pt-[17px] leading-[29px] font-bold md:max-w-[920px]">
        <span>До сплати сьогодні</span>
        <span className="text-2xl leading-[29px] text-accent">
          {formatPrice(plan.monthlyPrice[selected] * selected)}
        </span>
      </div>

      <button
        type="button"
        className="mx-auto mt-[39px] block h-[52px] w-full max-w-[440px] cursor-pointer rounded-lg bg-accent text-[15px] font-bold text-on-accent hover:brightness-110"
      >
        Продовжити до оплати
      </button>
      <Link
        to="/plans"
        className="mx-auto mt-[22px] block w-fit text-sm leading-[17px] text-accent hover:underline"
      >
        Назад до тарифів
      </Link>
    </div>
  )
}

export default PlanPeriodPage
