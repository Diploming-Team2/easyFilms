import { isAxiosError } from 'axios'
import { useState, type FormEvent } from 'react'
import { Modal } from '@/components/ui/Modal'
import { useUpdateProfile, type ProfileDto } from '@/hooks/useUserProfile'

interface EditProfileModalProps {
  open: boolean
  onOpenChange: (open: boolean) => void
  profile?: ProfileDto
}

function extractApiError(error: unknown): string {
  if (!isAxiosError(error)) {
    return 'Не вдалося оновити профіль. Спробуйте ще раз.'
  }

  const data = error.response?.data
  if (Array.isArray(data) && typeof data[0] === 'string') {
    return data[0]
  }
  if (data && typeof data === 'object') {
    if ('message' in data && typeof data.message === 'string') {
      return data.message
    }
    if ('errors' in data && data.errors && typeof data.errors === 'object') {
      const firstErrors = Object.values(data.errors as Record<string, string[]>).flat()
      if (firstErrors.length > 0) {
        return firstErrors[0]
      }
    }
  }

  return 'Не вдалося оновити профіль. Перевірте введені дані.'
}

interface EditProfileFormProps {
  profile?: ProfileDto
  onClose: () => void
}

function EditProfileForm({ profile, onClose }: EditProfileFormProps) {
  const [displayName, setDisplayName] = useState(profile?.displayName ?? '')
  const [userName, setUserName] = useState(profile?.userName ?? '')
  const [validationError, setValidationError] = useState<string | null>(null)

  const updateProfile = useUpdateProfile()

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault()
    setValidationError(null)

    const cleanedUserName = userName.trim().replace(/^@+/, '')
    if (cleanedUserName.length < 3) {
      setValidationError('Ім’я користувача має містити щонайменше 3 символи.')
      return
    }

    updateProfile.mutate(
      {
        displayName: displayName.trim(),
        userName: cleanedUserName,
      },
      {
        onSuccess: onClose,
      }
    )
  }

  const errorMessage = validationError ?? (updateProfile.isError ? extractApiError(updateProfile.error) : null)

  return (
    <form onSubmit={handleSubmit} className="mt-5 flex flex-col gap-4">
      <div>
        <label htmlFor="edit-display-name" className="block text-xs font-medium text-fg-secondary">
          Відображуване ім’я
        </label>
        <input
          id="edit-display-name"
          type="text"
          maxLength={100}
          value={displayName}
          onChange={(e) => setDisplayName(e.target.value)}
          placeholder="[Відображуване ім’я]"
          className="mt-2 h-12 w-full rounded-xl border border-line bg-field px-4 text-sm text-fg outline-none placeholder:text-placeholder focus:border-accent"
        />
        <p className="mt-1.5 text-xs text-fg-muted">
          Якщо не вказано, на сайті показується ім’я користувача.
        </p>
      </div>

      <div>
        <label htmlFor="edit-user-name" className="block text-xs font-medium text-fg-secondary">
          Ім’я користувача
        </label>
        <input
          id="edit-user-name"
          type="text"
          maxLength={256}
          value={userName}
          onChange={(e) => setUserName(e.target.value)}
          placeholder="@[user_name]"
          className="mt-2 h-12 w-full rounded-xl border border-line bg-field px-4 text-sm text-fg outline-none placeholder:text-placeholder focus:border-accent"
        />
      </div>

      <div>
        <label htmlFor="edit-email" className="block text-xs font-medium text-fg-secondary">
          Електронна пошта
        </label>
        <input
          id="edit-email"
          type="email"
          value={profile?.email ?? ''}
          disabled
          placeholder="name@example.com"
          className="mt-2 h-12 w-full cursor-not-allowed rounded-xl border border-line bg-field px-4 text-sm text-fg-muted opacity-65 outline-none"
        />
      </div>

      {errorMessage && (
        <p role="alert" className="text-sm text-danger">
          {errorMessage}
        </p>
      )}

      <div className="mt-2 grid grid-cols-2 gap-3">
        <button
          type="button"
          onClick={onClose}
          disabled={updateProfile.isPending}
          className="h-12 rounded-xl border border-line bg-field text-sm font-bold text-fg transition-colors hover:border-line-strong disabled:opacity-50"
        >
          Скасувати
        </button>
        <button
          type="submit"
          disabled={updateProfile.isPending}
          className="h-12 rounded-xl bg-accent text-sm font-bold text-on-accent transition-all hover:brightness-110 disabled:opacity-50"
        >
          {updateProfile.isPending ? 'Збереження...' : 'Зберегти'}
        </button>
      </div>
    </form>
  )
}

export function EditProfileModal({ open, onOpenChange, profile }: EditProfileModalProps) {
  return (
    <Modal open={open} onOpenChange={onOpenChange} title="Редагувати профіль">
      <EditProfileForm profile={profile} onClose={() => onOpenChange(false)} />
    </Modal>
  )
}
