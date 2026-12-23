import { Link } from 'react-router'
import check from '../assets/check.svg'
import { formatPrice, plans } from '../lib/plans'

function PlansPage() {
  return (
    <div className="mt-10 text-center lg:mt-[72px]">
      <h1 className="text-[32px] leading-10 font-bold lg:text-[40px] lg:leading-[48px]">
        Оберіть тариф
      </h1>
      <p className="mt-[9px] leading-[19px] text-fg-secondary">Скасувати можна будь-коли</p>

      <div className="mx-auto mt-[41px] grid max-w-[380px] gap-6 text-left lg:max-w-[1188px] lg:grid-cols-3">
        {plans.map((plan) => (
          <section
            key={plan.id}
            className={`rounded-2xl bg-surface p-7 ${
              plan.popular ? 'border-2 border-accent' : 'border border-line'
            }`}
          >
            <div className={plan.popular ? 'h-[45px]' : 'lg:h-[47px]'}>
              {plan.popular && (
                <span className="inline-block rounded-[13px] bg-accent px-3 text-[13px] leading-[26px] font-bold text-on-accent">
                  Найпопулярніший
                </span>
              )}
            </div>
            <h2 className="text-[22px] leading-[27px] font-bold">{plan.name}</h2>
            <p className="mt-[7px] text-[32px] leading-[39px] font-bold">
              {formatPrice(plan.monthlyPrice[1])}
              <span className="ml-1.5 text-[15px] leading-none font-normal text-fg-muted">/ міс</span>
            </p>
            <ul className="mt-[21px] space-y-[13px] text-[15px] leading-[18px] text-fg-secondary">
              {plan.features.map((feature) => (
                <li key={feature} className="flex">
                  <img src={check} alt="" className="mr-3 ml-px" />
                  {feature}
                </li>
              ))}
            </ul>
            <Link
              to={`/plans/period?plan=${plan.id}`}
              aria-label={`Обрати тариф «${plan.name}»`}
              className={`mt-[21px] flex h-12 items-center justify-center rounded-[10px] pb-0.5 font-bold ${
                plan.popular
                  ? 'bg-accent text-on-accent hover:brightness-110'
                  : 'border border-line-strong hover:border-accent'
              }`}
            >
              Обрати
            </Link>
          </section>
        ))}
      </div>

      <Link
        to="/"
        className="mt-10 inline-block text-[15px] leading-[18px] text-accent hover:underline"
      >
        Пропустити зараз
      </Link>
    </div>
  )
}

export default PlansPage
