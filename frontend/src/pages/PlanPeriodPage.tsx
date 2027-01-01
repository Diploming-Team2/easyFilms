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
    <div className="mx-auto mt-4 max-w-[960px] lg:mt-[82px]">
      <h1 className="text-center text-[26px] leading-[31px] font-bold md:text-[32px] md:leading-[39px]">
        Оберіть період оплати
      </h1>
      <p className="mt-[9px] text-center text-[13px] leading-4 md:mt-[11px] md:text-sm md:leading-[17px] whitespace-pre text-fg-subtle">
        Тариф «{plan.name}»{'  ·  '}
        <Link to="/plans" className="hover:underline">
          Змінити
        </Link>
      </p>

      <fieldset className="mt-6 grid gap-4 md:mt-[53px] md:gap-5 md:max-w-[940px] md:grid-cols-3">
        <legend className="sr-only">Період оплати</legend>
        {periods.map((period) => {
          const isSelected = period.months === selected

          return (
            <label
              key={period.months}
              className={`relative h-[110px] cursor-pointer rounded-2xl border px-[15px] pt-[19px] md:h-[170px] md:px-[23px] md:pt-[21px] has-focus-visible:outline-2 has-focus-visible:outline-offset-2 has-focus-visible:outline-accent ${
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
                className={`absolute top-[19px] right-[19px] size-5 md:right-[23px] rounded-full border-2 ${
                  isSelected ? 'border-accent bg-accent' : 'border-line'
                }`}
              />
              <span className="block text-lg leading-[22px] font-bold">{period.title}</span>
              <span className="mt-2 block text-2xl leading-[29px] font-bold md:mt-[26px] md:text-[30px] md:leading-9">
                {formatPrice(plan.monthlyPrice[period.months])}
                <span className="relative ml-[9px] text-[13px] leading-none font-normal text-fg-subtle md:-top-0.5 md:ml-2.5">/ міс</span>
              </span>
              {period.badge && (
                <span
                  className={`mt-px block w-fit rounded-[13px] px-2.5 text-[11px] leading-[22px] font-bold md:mt-[18px] md:px-3 md:text-xs md:leading-[26px] ${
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

      <div className="mt-4 flex justify-between border-t border-line pt-[13px] text-[15px] leading-[25px] font-bold md:mt-10 md:pt-[17px] md:text-base md:leading-[29px] md:max-w-[920px]">
        <span>До сплати сьогодні</span>
        <span className="text-[22px] leading-[27px] text-accent md:text-2xl md:leading-[29px]">
          {formatPrice(plan.monthlyPrice[selected] * selected)}
        </span>
      </div>

      <Link
        to={`/plans/checkout?plan=${plan.id}&period=${selected}`}
        className="mx-auto mt-[29px] flex h-[52px] w-full max-w-[440px] items-center justify-center rounded-[10px] bg-accent text-[15px] font-bold text-on-accent hover:brightness-110 md:mt-[39px] md:rounded-lg"
      >
        Продовжити до оплати
      </Link>
      <Link
        to="/plans"
        className="mx-auto mt-5 block w-fit text-sm leading-[17px] font-bold text-accent md:mt-[22px] md:font-normal hover:underline"
      >
        Назад до тарифів
      </Link>
    </div>
  )
}

export default PlanPeriodPage
