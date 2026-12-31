import { isAxiosError } from 'axios'
import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router'
import { Modal } from '@/components/ui/Modal'
import { useDeleteAccount } from '@/hooks/useUserProfile'

interface DeleteAccountModalProps {
  open: boolean
  onOpenChange: (open: boolean) => void
  userName?: string | null
}

function extractDeleteError(error: unknown): string {
  if (!isAxiosError(error)) {
    return 'Не вдалося видалити акаунт. Спробуйте ще раз.'
  }

  const data = error.response?.data
  if (data && typeof data === 'object' && 'message' in data && typeof data.message === 'string') {
    return data.message
  }
  if (Array.isArray(data) && typeof data[0] === 'string') {
    return data[0]
  }

  return 'Невірне ім’я акаунта або пароль.'
}

interface DeleteAccountFormProps {
  userName?: string | null
  onClose: () => void
}

function DeleteAccountForm({ userName, onClose }: DeleteAccountFormProps) {
  const [confirmation, setConfirmation] = useState('')
  const navigate = useNavigate()
  const deleteAccount = useDeleteAccount()

  const hasInput = confirmation.trim().length > 0

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault()
    if (!hasInput) return

    deleteAccount.mutate(confirmation, {
      onSuccess: () => {
        onClose()
        navigate('/', { replace: true })
      },
    })
  }

  return (
    <form onSubmit={handleSubmit} className="mt-5 flex flex-col">
      <label htmlFor="delete-account-confirmation" className="block text-xs font-medium text-fg-secondary">
        Щоб підтвердити, введіть ім’я свого акаунта або пароль
      </label>
      <input
        id="delete-account-confirmation"
        type="text"
        autoComplete="off"
        value={confirmation}
        onChange={(e) => setConfirmation(e.target.value)}
        placeholder={userName ? `@${userName}` : '@[user_name]'}
        className={`mt-2 h-12 w-full rounded-xl border bg-field px-4 text-sm text-fg outline-none placeholder:text-placeholder transition-colors ${
          hasInput ? 'border-danger' : 'border-line focus:border-danger'
        }`}
      />

      {deleteAccount.isError && (
        <p role="alert" className="mt-2.5 text-sm text-danger">
          {extractDeleteError(deleteAccount.error)}
        </p>
      )}

      <div className="mt-5 grid grid-cols-2 gap-3">
        <button
          type="button"
          onClick={onClose}
          disabled={deleteAccount.isPending}
          className="h-12 rounded-xl border border-line bg-field text-sm font-bold text-fg transition-colors hover:border-line-strong disabled:opacity-50"
        >
          Скасувати
        </button>
        <button
          type="submit"
          disabled={!hasInput || deleteAccount.isPending}
          className={`h-12 rounded-xl text-sm font-bold transition-all ${
            hasInput && !deleteAccount.isPending
              ? 'bg-danger text-on-accent hover:brightness-110'
              : 'cursor-not-allowed bg-danger/35 text-fg/50'
          }`}
        >
          {deleteAccount.isPending ? 'Видалення...' : 'Видалити'}
        </button>
      </div>
    </form>
  )
}

export function DeleteAccountModal({ open, onOpenChange, userName }: DeleteAccountModalProps) {
  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title="Видалити акаунт?"
      description="Ви втратите підписку, історію переглядів і список «Мій список». Цю дію не можна скасувати."
    >
      <DeleteAccountForm userName={userName} onClose={() => onOpenChange(false)} />
    </Modal>
  )
}
