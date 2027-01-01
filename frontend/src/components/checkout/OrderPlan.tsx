import { Link } from 'react-router'
import check from '@/assets/check.svg'
import { formatPrice, type PeriodMonths, type Plan } from '@/lib/plans'

interface OrderPlanProps {
  plan: Plan
  period: PeriodMonths
}

function OrderPlan({ plan, period }: OrderPlanProps) {
  return (
    <>
      <div className="flex items-baseline justify-between">
        <h3 className="text-[15px] leading-[18px] font-bold lg:text-base lg:leading-[19px]">Тариф «{plan.name}»</h3>
        <Link to="/plans" className="text-[13px] leading-4 text-accent hover:underline lg:text-sm lg:leading-[17px]">
          Змінити
        </Link>
      </div>
      <p className="mt-1.5 text-[13px] leading-4 text-fg-subtle lg:mt-[9px] lg:text-sm lg:leading-[17px]">
        {formatPrice(plan.monthlyPrice[period])} / міс
      </p>
      <ul className="mt-3.5 space-y-2 text-[13px] leading-4 lg:mt-[29px] lg:space-y-[13px] lg:text-sm lg:leading-[17px]">
        {plan.features.map((feature) => (
          <li key={feature} className="flex items-center">
            <img src={check} alt="" className="mr-[11px] lg:mr-[13px]" />
            {feature}
          </li>
        ))}
      </ul>
    </>
  )
}

export default OrderPlan
