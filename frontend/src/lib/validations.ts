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

export const registerSchema = z.object({
  name: z.string().trim().min(1, 'Вкажіть ім’я').max(50, 'Не більше 50 символів'),
  email: emailSchema,
  password: passwordSchema,
  acceptTerms: z.boolean().refine((value) => value, 'Потрібно прийняти умови'),
})

export type RegisterFormValues = z.infer<typeof registerSchema>
