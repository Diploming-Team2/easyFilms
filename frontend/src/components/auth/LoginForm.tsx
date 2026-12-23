import { useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { Link, useLocation, useNavigate } from 'react-router'
import { getErrorStatus, tooManyRequestsMessage } from '../../lib/errors'
import { loginSchema, type LoginFormValues } from '../../lib/validations'
import { useLogin } from '../../hooks/useAuth'
import PasswordInput from './PasswordInput'
import GoogleButton from './GoogleButton'
import {
  bottomTextClass,
  checkboxClass,
  errorClass,
  formClass,
  inputClass,
  labelClass,
  submitButtonClass,
  subtitleClass,
  titleClass,
} from './formStyles'

function getLoginError(error: Error) {
  const status = getErrorStatus(error)

  if (status === 401) {
    return 'Невірна електронна пошта або пароль'
  }
  if (status === 403) {
    return 'Акаунт заблоковано'
  }
  if (status === 429) {
    return tooManyRequestsMessage
  }
  return 'Не вдалося увійти. Спробуйте ще раз.'
}

function LoginForm() {
  const navigate = useNavigate()
  const location = useLocation()
  const loginUser = useLogin()
  const message = (location.state as { message?: string } | null)?.message

  const {
    register,
    handleSubmit,
    setError,
    control,
    formState: { errors },
  } = useForm<LoginFormValues>({
    resolver: zodResolver(loginSchema),
    defaultValues: { email: '', password: '', rememberMe: false },
  })
  const rememberMe = useWatch({ control, name: 'rememberMe' })

  const onSubmit = (values: LoginFormValues) => {
    loginUser.mutate(values, {
      onSuccess: () => navigate('/'),
      onError: (error) => setError('root', { message: getLoginError(error) }),
    })
  }

  return (
    <div className="w-full max-w-[400px]">
      <h1 className={titleClass}>З поверненням</h1>
      <p className={subtitleClass}>Увійдіть, щоб продовжити перегляд</p>

      {message && <p className="mt-4 text-sm text-accent">{message}</p>}

      <form onSubmit={handleSubmit(onSubmit)} noValidate className={formClass}>
        <label className={labelClass}>
          Електронна пошта
          <input
            {...register('email')}
            type="email"
            autoComplete="email"
            placeholder="name@example.com"
            className={`mt-1.5 lg:mt-2 ${inputClass}`}
          />
          {errors.email && <span className={errorClass}>{errors.email.message}</span>}
        </label>

        <div>
          <label htmlFor="password" className={labelClass}>
            Пароль
          </label>
          <PasswordInput
            {...register('password')}
            id="password"
            autoComplete="current-password"
            placeholder="Ваш пароль"
          />
          {errors.password && <span className={errorClass}>{errors.password.message}</span>}
        </div>

        <div className="flex items-center justify-between lg:mt-[3px]">
          <label className="flex items-center gap-2.5 text-[13px] text-fg-secondary lg:ml-1 lg:gap-[13px] lg:text-sm">
            <input {...register('rememberMe')} type="checkbox" className={checkboxClass} />
            Запам’ятати мене
          </label>
          <Link to="/forgot-password" className="text-[13px] leading-4 text-accent lg:text-base lg:leading-[19px] lg:font-bold">
            Забули пароль?
          </Link>
        </div>

        {errors.root && <p className="text-sm text-danger">{errors.root.message}</p>}

        <button type="submit" disabled={loginUser.isPending} className={`mt-1.5 lg:mt-[3px] ${submitButtonClass}`}>
          {loginUser.isPending ? 'Вхід…' : 'Увійти'}
        </button>
      </form>

      <GoogleButton rememberMe={rememberMe} />

      <p className={bottomTextClass}>
        Немає акаунта?{' '}
        <Link to="/register" className="font-bold text-accent">
          Зареєструватися
        </Link>
      </p>
    </div>
  )
}

export default LoginForm
