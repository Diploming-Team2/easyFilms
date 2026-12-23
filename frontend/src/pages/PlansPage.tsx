import { Link } from 'react-router'
import check from '../assets/check.svg'
import { formatPrice, plans } from '../lib/plans'

function PlansPage() {
  return (
    <div className="mt-4 text-center lg:mt-[72px]">
      <h1 className="text-[28px] leading-[34px] font-bold lg:text-[40px] lg:leading-[48px]">
        Оберіть тариф
      </h1>
      <p className="mt-2 text-sm leading-[17px] text-fg-subtle lg:mt-[9px] lg:text-base lg:leading-[19px] lg:text-fg-secondary">Скасувати можна будь-коли</p>

      <div className="mx-auto mt-[27px] grid max-w-[380px] gap-4 text-left lg:mt-[41px] lg:max-w-[1188px] lg:grid-cols-3 lg:gap-6">
        {plans.map((plan) => (
          <section
            key={plan.id}
            className={`relative rounded-2xl lg:bg-surface lg:p-7 ${
              plan.popular
                ? 'border-2 border-accent bg-accent-soft px-3.5 pt-5 pb-4'
                : 'border border-line bg-surface px-[15px] pt-[21px] pb-[17px]'
            }`}
          >
            <div className={plan.popular ? 'lg:h-[45px]' : 'lg:h-[47px]'}>
              {plan.popular && (
                <span className="absolute top-[22px] right-3.5 rounded-[13px] bg-accent px-2.5 text-[11px] leading-6 font-bold text-on-accent lg:static lg:inline-block lg:px-3 lg:text-[13px] lg:leading-[26px]">
                  Найпопулярніший
                </span>
              )}
            </div>
            <h2 className="text-xl leading-6 font-bold lg:text-[22px] lg:leading-[27px]">{plan.name}</h2>
            <p className="mt-4 text-[30px] leading-9 font-bold lg:mt-[7px] lg:text-[32px] lg:leading-[39px]">
              {formatPrice(plan.monthlyPrice[1])}
              <span className="relative -top-0.5 ml-2.5 text-[13px] leading-none font-normal text-fg-subtle lg:static lg:ml-1.5 lg:text-[15px] lg:text-fg-muted">/ міс</span>
            </p>
            <ul className="mt-5 space-y-[11px] text-sm leading-[17px] lg:mt-[21px] lg:space-y-[13px] lg:text-[15px] lg:leading-[18px] lg:text-fg-secondary">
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
              className={`mt-[43px] flex h-[46px] items-center justify-center rounded-[10px] text-[15px] font-bold lg:mt-[21px] lg:h-12 lg:pb-0.5 lg:text-base ${
                plan.popular
                  ? 'bg-accent text-on-accent hover:brightness-110'
                  : 'border border-line hover:border-accent lg:border-line-strong'
              }`}
            >
              Обрати
            </Link>
          </section>
        ))}
      </div>

      <Link
        to="/"
        className="mt-[22px] inline-block text-sm leading-[17px] font-bold text-accent lg:mt-10 lg:text-[15px] lg:leading-[18px] lg:font-normal hover:underline"
      >
        Пропустити зараз
      </Link>
    </div>
  )
}

export default PlansPage
