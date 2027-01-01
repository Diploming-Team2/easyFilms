import { z } from 'zod'

const emailSchema = z
  .string()
  .trim()
  .min(1, 'Вкажіть електронну пошту')
  .max(256, 'Не більше 256 символів')
  .pipe(z.email('Некоректна електронна пошта'))

const passwordSchema = z
  .string()
  .min(8, 'Щонайменше 8 символів')
  .max(128, 'Не більше 128 символів')
  .regex(/[A-Z]/, 'Потрібна велика латинська літера')
  .regex(/[a-z]/, 'Потрібна мала латинська літера')
  .regex(/[0-9]/, 'Потрібна цифра')

export const registerSchema = z
  .object({
    name: z.string().trim().min(1, 'Вкажіть ім’я').max(50, 'Не більше 50 символів'),
    email: emailSchema,
    password: passwordSchema,
    confirmPassword: z.string().min(1, 'Повторіть пароль'),
    acceptTerms: z.boolean().refine((value) => value, 'Потрібно прийняти умови'),
  })
  .refine((values) => values.password === values.confirmPassword, {
    message: 'Паролі не збігаються',
    path: ['confirmPassword'],
  })

export const loginSchema = z.object({
  email: emailSchema,
  password: z.string().min(1, 'Вкажіть пароль'),
  rememberMe: z.boolean(),
})

export const forgotPasswordSchema = z.object({
  email: emailSchema,
})

export const resetPasswordSchema = z
  .object({
    newPassword: passwordSchema,
    confirmPassword: z.string().min(1, 'Повторіть пароль'),
  })
  .refine((values) => values.newPassword === values.confirmPassword, {
    message: 'Паролі не збігаються',
    path: ['confirmPassword'],
  })

export type RegisterFormValues = z.infer<typeof registerSchema>
export type LoginFormValues = z.infer<typeof loginSchema>
export type ForgotPasswordFormValues = z.infer<typeof forgotPasswordSchema>
export type ResetPasswordFormValues = z.infer<typeof resetPasswordSchema>

function isCardActive(expiry: string) {
  const [month, year] = expiry.split(' / ').map(Number)
  return new Date(2000 + year, month) > new Date()
}

export const cardSchema = z.object({
  cardNumber: z.string().regex(/^(\d{4} ){3}\d{4}$/, 'Вкажіть 16 цифр номера'),
  expiry: z
    .string()
    .regex(/^(0[1-9]|1[0-2]) \/ \d{2}$/, 'Вкажіть місяць і рік')
    .refine(isCardActive, 'Термін дії минув'),
  cvv: z.string().regex(/^\d{3}$/, 'Вкажіть 3 цифри'),
  cardHolder: z.string().trim().min(1, 'Вкажіть ім’я власника').max(50, 'Не більше 50 символів'),
})
