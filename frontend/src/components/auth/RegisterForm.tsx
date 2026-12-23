import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { Link, useNavigate } from 'react-router'
import { isAxiosError } from 'axios'
import { getErrorStatus, tooManyRequestsMessage } from '../../lib/errors'
import { registerSchema, type RegisterFormValues } from '../../lib/validations'
import { useRegister } from '../../hooks/useAuth'
import PasswordInput from './PasswordInput'
import GoogleButton from './GoogleButton'
import {
  errorClass,
  inputClass,
  labelClass,
  submitButtonClass,
  subtitleClass,
  titleClass,
} from './formStyles'

function RegisterForm() {
  const navigate = useNavigate()
  const registerUser = useRegister()

  const {
    register,
    handleSubmit,
    setError,
    formState: { errors },
  } = useForm<RegisterFormValues>({
    resolver: zodResolver(registerSchema),
    defaultValues: { name: '', email: '', password: '', confirmPassword: '', acceptTerms: false },
  })

  const onSubmit = (values: RegisterFormValues) => {
    registerUser.mutate(
      { email: values.email, password: values.password },
      {
        onSuccess: () => navigate('/'),
        onError: (error) => {
          const serverErrors = isAxiosError(error) ? error.response?.data?.errors : undefined
          if (getErrorStatus(error) === 429) {
            setError('root', { message: tooManyRequestsMessage })
          } else if (serverErrors?.Email) {
            setError('email', { message: 'Ця електронна пошта вже зареєстрована' })
          } else {
            setError('root', { message: 'Не вдалося зареєструватися. Спробуйте ще раз.' })
          }
        },
      },
    )
  }

  return (
    <div className="w-full max-w-[400px]">
      <h1 className={titleClass}>Створіть акаунт</h1>
      <p className={subtitleClass}>Почніть дивитися вже сьогодні</p>

      <form onSubmit={handleSubmit(onSubmit)} noValidate className="mt-5 flex flex-col gap-[18px]">
        <label className={labelClass}>
          Ім’я
          <input
            {...register('name')}
            type="text"
            autoComplete="name"
            placeholder="Ваше ім’я"
            className={`mt-2 ${inputClass}`}
          />
          {errors.name && <span className={errorClass}>{errors.name.message}</span>}
        </label>

        <label className={labelClass}>
          Електронна пошта
          <input
            {...register('email')}
            type="email"
            autoComplete="email"
            placeholder="name@example.com"
            className={`mt-2 ${inputClass}`}
          />
          {errors.email && <span className={errorClass}>{errors.email.message}</span>}
        </label>

        <div>
          <label htmlFor="password" className={labelClass}>
            Пароль
          </label>
          <PasswordInput
            {...register('password', { deps: 'confirmPassword' })}
            id="password"
            autoComplete="new-password"
            placeholder="Щонайменше 8 символів"
          />
          {errors.password && <span className={errorClass}>{errors.password.message}</span>}
        </div>

        <div>
          <label htmlFor="confirmPassword" className={labelClass}>
            Повторіть пароль
          </label>
          <PasswordInput
            {...register('confirmPassword')}
            id="confirmPassword"
            autoComplete="new-password"
            placeholder="Ще раз той самий пароль"
          />
          {errors.confirmPassword && (
            <span className={errorClass}>{errors.confirmPassword.message}</span>
          )}
        </div>

        <div>
          <label className="flex items-start gap-2.5 text-sm leading-[1.4] text-fg-secondary">
            <input {...register('acceptTerms')} type="checkbox" className="size-5 shrink-0 accent-accent" />
            Я приймаю Умови використання та Політику конфіденційності
          </label>
          {errors.acceptTerms && <span className={errorClass}>{errors.acceptTerms.message}</span>}
        </div>

        {errors.root && <p className="text-sm text-danger">{errors.root.message}</p>}

        <button type="submit" disabled={registerUser.isPending} className={`mt-0.5 ${submitButtonClass}`}>
          {registerUser.isPending ? 'Реєстрація…' : 'Зареєструватися'}
        </button>
      </form>

      <GoogleButton />

      <p className="mt-[19px] text-center text-[15px] leading-[18px] text-fg-secondary">
        Вже маєте акаунт?{' '}
        <Link to="/login" className="font-bold text-accent">
          Увійти
        </Link>
        {' · '}
        <Link to="/forgot-password" className="font-bold text-accent">
          Забули пароль?
        </Link>
      </p>
    </div>
  )
}

export default RegisterForm
