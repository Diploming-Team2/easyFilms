import { Modal } from '@/components/ui/Modal'
import { useCancelSubscription } from '@/hooks/useSubscription'
import { formatDate } from '@/utils/formatDate'

interface CancelSubscriptionModalProps {
  open: boolean
  onOpenChange: (open: boolean) => void
  expiresAt?: string
}

export function CancelSubscriptionModal({ open, onOpenChange, expiresAt }: CancelSubscriptionModalProps) {
  const cancel = useCancelSubscription()

  const handleConfirm = () => cancel.mutate(undefined, { onSuccess: () => onOpenChange(false) })

  return (
    <Modal
      open={open}
      onOpenChange={onOpenChange}
      title="Скасувати підписку?"
      description={expiresAt ? `Тариф діятиме до ${formatDate(expiresAt)}.` : ''}
    >
      {cancel.isError && (
        <p role="alert" className="mt-4 text-sm text-danger">
          Не вдалося скасувати підписку. Спробуйте ще раз.
        </p>
      )}
      <div className="mt-6 grid grid-cols-2 gap-3">
        <button
          type="button"
          onClick={() => onOpenChange(false)}
          className="h-12 rounded-xl border border-line bg-field text-sm font-bold text-fg transition-colors hover:border-line-strong"
        >
          Залишити
        </button>
        <button
          type="button"
          onClick={handleConfirm}
          disabled={cancel.isPending}
          className="h-12 rounded-xl bg-fg text-sm font-bold text-page transition-opacity hover:opacity-90 disabled:opacity-60"
        >
          Скасувати
        </button>
      </div>
    </Modal>
  )
}
