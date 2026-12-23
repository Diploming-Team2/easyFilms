import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { Link, useNavigate, useSearchParams } from 'react-router'
import { isAxiosError } from 'axios'
import { getErrorStatus, tooManyRequestsMessage } from '../../lib/errors'
import { resetPasswordSchema, type ResetPasswordFormValues } from '../../lib/validations'
import { useResetPassword } from '../../hooks/useAuth'
import PasswordInput from './PasswordInput'
import {
  errorClass,
  formClass,
  labelClass,
  submitButtonClass,
  subtitleClass,
  titleClass,
} from './formStyles'

function ResetPasswordForm() {
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const email = searchParams.get('email')
  const token = searchParams.get('token')
  const resetPassword = useResetPassword()

  const {
    register,
    handleSubmit,
    setError,
    formState: { errors },
  } = useForm<ResetPasswordFormValues>({
    resolver: zodResolver(resetPasswordSchema),
    defaultValues: { newPassword: '', confirmPassword: '' },
  })

  if (!email || !token) {
    return (
      <div className="w-full max-w-[400px]">
        <h1 className={titleClass}>Новий пароль</h1>
        <p className="mt-4 text-danger">Посилання недійсне або застаріле.</p>
        <Link to="/forgot-password" className="mt-4 inline-block font-bold text-accent">
          Запросити нове посилання
        </Link>
      </div>
    )
  }

  const onSubmit = (values: ResetPasswordFormValues) => {
    resetPassword.mutate(
      { email, token, newPassword: values.newPassword },
      {
        onSuccess: () =>
          navigate('/login', { state: { message: 'Пароль змінено. Увійдіть з новим паролем.' } }),
        onError: (error) => {
          const serverErrors = isAxiosError(error) ? error.response?.data?.errors : undefined
          if (getErrorStatus(error) === 429) {
            setError('root', { message: tooManyRequestsMessage })
          } else if (serverErrors?.InvalidToken) {
            setError('root', { type: 'invalidToken', message: 'Посилання недійсне або застаріле.' })
          } else {
            setError('root', { message: 'Не вдалося змінити пароль. Спробуйте ще раз.' })
          }
        },
      },
    )
  }

  return (
    <div className="w-full max-w-[400px]">
      <h1 className={titleClass}>Новий пароль</h1>
      <p className={subtitleClass}>Придумайте новий пароль для входу в акаунт.</p>

      <form onSubmit={handleSubmit(onSubmit)} noValidate className={formClass}>
        <div>
          <label htmlFor="newPassword" className={labelClass}>
            Новий пароль
          </label>
          <PasswordInput
            {...register('newPassword')}
            id="newPassword"
            autoComplete="new-password"
            placeholder="Щонайменше 8 символів"
          />
          {errors.newPassword && <span className={errorClass}>{errors.newPassword.message}</span>}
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

        {errors.root && (
          <p className="text-sm text-danger">
            {errors.root.message}{' '}
            {errors.root.type === 'invalidToken' && (
              <Link to="/forgot-password" className="font-bold text-accent">
                Запросити нове посилання
              </Link>
            )}
          </p>
        )}

        <button type="submit" disabled={resetPassword.isPending} className={`mt-1 lg:mt-0 ${submitButtonClass}`}>
          {resetPassword.isPending ? 'Зберігаємо…' : 'Зберегти пароль'}
        </button>
      </form>
    </div>
  )
}

export default ResetPasswordForm
