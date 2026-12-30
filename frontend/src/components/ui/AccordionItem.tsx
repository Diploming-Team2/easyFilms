import type { ReactNode } from 'react'

interface AccordionItemProps {
  badge: ReactNode
  title: string
  subtitle: string
  value: string
  isOpen: boolean
  onToggle: () => void
  children: ReactNode
}

function AccordionItem({
  badge,
  title,
  subtitle,
  value,
  isOpen,
  onToggle,
  children,
}: AccordionItemProps) {
  return (
    <div className="overflow-hidden rounded-2xl border border-line bg-surface">
      {/* clickable header row */}
      <button
        type="button"
        onClick={onToggle}
        aria-expanded={isOpen}
        className="flex w-full items-center justify-between gap-4 px-5 py-4 text-left transition-colors hover:bg-white/[0.02]"
      >
        {/* badge and title with subtitle */}
        <div className="flex items-center gap-4">
          <div className="flex h-11 w-11 shrink-0 items-center justify-center rounded-xl border border-line text-xs font-bold text-fg-secondary overflow-hidden">
            {badge}
          </div>
          <div>
            <p className="text-sm font-bold text-fg">{title}</p>
            <p className="mt-0.5 text-xs text-fg-muted">{subtitle}</p>
          </div>
        </div>

        {/* current value and rotating '+' icon */}
        <div className="flex shrink-0 items-center gap-4">
          <span className="text-sm font-medium text-accent">{value}</span>
          <span
            className={`text-xl leading-none text-fg-secondary transition-transform duration-200 ${
              isOpen ? 'rotate-45' : ''
            }`}
          >
            +
          </span>
        </div>
      </button>

      {/* content in accordion */}
      {isOpen && (
        <div className="border-t border-line px-5 py-4">
          {children}
        </div>
      )}
    </div>
  )
}

export default AccordionItem