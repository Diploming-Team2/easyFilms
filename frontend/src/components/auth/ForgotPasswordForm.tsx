import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { Link } from 'react-router'
import { getErrorStatus, tooManyRequestsMessage } from '../../lib/errors'
import { forgotPasswordSchema, type ForgotPasswordFormValues } from '../../lib/validations'
import { useForgotPassword } from '../../hooks/useAuth'
import {
  errorClass,
  inputClass,
  labelClass,
  submitButtonClass,
  titleClass,
} from './formStyles'

function ForgotPasswordForm() {
  const forgotPassword = useForgotPassword()

  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<ForgotPasswordFormValues>({
    resolver: zodResolver(forgotPasswordSchema),
    defaultValues: { email: '' },
  })

  const onSubmit = (values: ForgotPasswordFormValues) => {
    forgotPassword.mutate(values.email)
  }

  return (
    <div className="w-full max-w-[400px]">
      <h1 className={titleClass}>Відновлення пароля</h1>
      <p className="mt-2 max-w-[370px] leading-6 text-fg-secondary">
        Вкажіть пошту, і ми надішлемо посилання для створення нового пароля.
      </p>

      <form onSubmit={handleSubmit(onSubmit)} noValidate className="mt-5 flex flex-col gap-[18px]">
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

        {forgotPassword.isSuccess && (
          <p className="text-sm text-accent">
            Якщо акаунт з такою поштою існує, ми надіслали на неї посилання для створення нового
            пароля.
          </p>
        )}
        {forgotPassword.isError && (
          <p className="text-sm text-danger">
            {getErrorStatus(forgotPassword.error) === 429
              ? tooManyRequestsMessage
              : 'Не вдалося надіслати посилання. Спробуйте ще раз.'}
          </p>
        )}

        <button type="submit" disabled={forgotPassword.isPending} className={submitButtonClass}>
          {forgotPassword.isPending ? 'Надсилаємо…' : 'Надіслати посилання'}
        </button>
      </form>

      <Link to="/login" className="mt-[18px] block text-center text-[15px] leading-[18px] font-bold text-accent">
        ← Назад до входу
      </Link>
    </div>
  )
}

export default ForgotPasswordForm
