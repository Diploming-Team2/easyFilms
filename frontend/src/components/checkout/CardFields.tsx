import { useFormContext } from 'react-hook-form'
import type { z } from 'zod'
import { errorClass } from '@/components/auth/formStyles'
import type { cardSchema } from '@/lib/validations'
import { formatCardExpiry, formatCardNumber, formatCvv } from '@/utils/formatCard'
import { checkoutInputClass } from './checkoutStyles'

type CardFormValues = z.infer<typeof cardSchema>

const fields: {
  name: keyof CardFormValues
  label: string
  placeholder: string
  className: string
  format?: (value: string) => string
}[] = [
  {
    name: 'cardNumber',
    label: 'Номер картки',
    placeholder: '0000 0000 0000 0000',
    className: 'col-span-2 lg:col-span-3',
    format: formatCardNumber,
  },
  { name: 'expiry', label: 'Термін дії', placeholder: 'ММ / РР', className: '', format: formatCardExpiry },
  { name: 'cvv', label: 'CVV', placeholder: '•••', className: '', format: formatCvv },
  { name: 'cardHolder', label: 'Ім’я власника', placeholder: 'Як на картці', className: 'col-span-2 lg:col-span-1' },
]

function CardFields() {
  const {
    register,
    setValue,
    formState: { errors },
  } = useFormContext<CardFormValues>()

  return (
    <div className="mt-[15px] grid grid-cols-2 gap-3.5 lg:mt-[22px] lg:grid-cols-[260px_200px_1fr] lg:gap-x-6 lg:gap-y-5">
      {fields.map(({ name, label, placeholder, className, format }) => (
        <div key={name} className={className}>
          <label htmlFor={name} className="block text-[13px] leading-4 text-fg-secondary">
            {label}
          </label>
          <input
            {...register(name, {
              onChange: (event) => format && setValue(name, format(event.target.value)),
            })}
            id={name}
            placeholder={placeholder}
            inputMode={format ? 'numeric' : 'text'}
            autoComplete="off"
            aria-invalid={Boolean(errors[name])}
            className={`mt-1.5 ${checkoutInputClass}`}
          />
          {errors[name] && <span className={errorClass}>{errors[name].message}</span>}
        </div>
      ))}
    </div>
  )
}

export default CardFields
