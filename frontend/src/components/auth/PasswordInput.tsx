import { useState, type ComponentProps } from 'react'
import { inputClass } from './formStyles'

function PasswordInput(props: ComponentProps<'input'>) {
  const [visible, setVisible] = useState(false)

  return (
    <div className="relative mt-1.5 lg:mt-2">
      <input {...props} type={visible ? 'text' : 'password'} className={`${inputClass} pr-24`} />
      <button
        type="button"
        onClick={() => setVisible(!visible)}
        className="absolute top-1/2 right-4 -translate-y-1/2 text-[13px] text-accent lg:right-2.5 lg:text-sm lg:font-bold"
      >
        {visible ? 'Сховати' : 'Показати'}
      </button>
    </div>
  )
}

export default PasswordInput
