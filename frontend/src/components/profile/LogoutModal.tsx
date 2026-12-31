import { useQueryClient } from '@tanstack/react-query'
import { useNavigate } from 'react-router'
import { Modal } from '@/components/ui/Modal'
import { useAuthStore } from '@/stores/useAuthStore'

interface LogoutModalProps {
  open: boolean
  onOpenChange: (open: boolean) => void
}

export function LogoutModal({ open, onOpenChange }: LogoutModalProps) {
  const logout = useAuthStore((state) => state.logout)
  const queryClient = useQueryClient()
  const navigate = useNavigate()

  const handleConfirm = () => {
    logout()
    queryClient.clear()
    onOpenChange(false)
    navigate('/', { replace: true })
  }

  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title="Вийти з акаунта?"
      description="Ви завжди зможете повернутися та продовжити перегляд із того самого місця."
    >
      <div className="mt-6 grid grid-cols-2 gap-3">
        <button
          type="button"
          onClick={() => onOpenChange(false)}
          className="h-12 rounded-xl border border-line bg-field text-sm font-bold text-fg transition-colors hover:border-line-strong"
        >
          Скасувати
        </button>
        <button
          type="button"
          onClick={handleConfirm}
          className="h-12 rounded-xl bg-fg text-sm font-bold text-page transition-opacity hover:opacity-90"
        >
          Вийти
        </button>
      </div>
    </Modal>
  )
}

