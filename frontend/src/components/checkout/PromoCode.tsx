import { useState } from 'react'
import { errorClass } from '@/components/auth/formStyles'
import { checkoutInputClass } from './checkoutStyles'

function PromoCode() {
  const [code, setCode] = useState('')
  const [isRejected, setIsRejected] = useState(false)

  return (
    <div className="mt-[15px] lg:mt-5">
      <div className="flex gap-2 lg:gap-6">
        <input
          value={code}
          onChange={(event) => {
            setCode(event.target.value)
            setIsRejected(false)
          }}
          placeholder="Введіть промокод"
          aria-label="Промокод"
          maxLength={50}
          className={`min-w-0 flex-1 ${checkoutInputClass}`}
        />
        <button
          type="button"
          onClick={() => setIsRejected(code.trim() !== '')}
          className="h-12 w-[100px] rounded-[10px] border border-line text-[15px] font-bold transition-colors hover:border-fg-muted lg:w-[228px] lg:rounded-lg"
        >
          <span className="lg:hidden">ОК</span>
          <span className="hidden lg:inline">Застосувати</span>
        </button>
      </div>
      {isRejected && (
        <span role="alert" className={errorClass}>
          Такого промокоду немає
        </span>
      )}
    </div>
  )
}

export default PromoCode
