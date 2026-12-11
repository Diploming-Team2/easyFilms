import { useState, type ComponentProps } from 'react'
import { inputClass } from './formStyles'

function PasswordInput(props: ComponentProps<'input'>) {
  const [visible, setVisible] = useState(false)

  return (
    <div className="relative mt-2">
      <input {...props} type={visible ? 'text' : 'password'} className={`${inputClass} pr-24`} />
      <button
        type="button"
        onClick={() => setVisible(!visible)}
        className="absolute top-1/2 right-3 -translate-y-1/2 text-sm font-bold text-accent"
      >
        {visible ? 'Сховати' : 'Показати'}
      </button>
    </div>
  )
}

export default PasswordInput
