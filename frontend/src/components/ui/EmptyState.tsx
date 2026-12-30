import type { ReactNode } from 'react'
import { Link } from 'react-router'

interface EmptyStateProps {
  icon?: string | ReactNode
  iconAlt?: string
  title: string
  description: string
  actionLabel?: string
  actionTo?: string
  onAction?: () => void
  className?: string
}

const actionClass =
  'mt-6 rounded-xl bg-accent px-6 py-3 text-sm font-bold text-on-accent transition-opacity hover:opacity-90'

export function EmptyState({
  icon,
  iconAlt = '',
  title,
  description,
  actionLabel,
  actionTo,
  onAction,
  className = 'mt-4',
}: EmptyStateProps) {
  return (
    <div
      className={`${className} flex flex-col items-center justify-center rounded-2xl border border-dashed border-line bg-surface px-6 py-8 text-center`}
    >
      {typeof icon === 'string' ? (
        <img src={icon} alt={iconAlt} width={56} height={56} />
      ) : (
        icon
      )}

      <h3 className="mt-4 text-base font-bold text-fg">{title}</h3>
      <p className="mt-1.5 max-w-xl text-sm text-fg-muted">{description}</p>

      {actionLabel && actionTo && (
        <Link to={actionTo} className={actionClass}>
          {actionLabel}
        </Link>
      )}

      {actionLabel && !actionTo && onAction && (
        <button type="button" onClick={onAction} className={actionClass}>
          {actionLabel}
        </button>
      )}
    </div>
  )
}

