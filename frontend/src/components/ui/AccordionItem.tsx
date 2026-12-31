import * as RadixAccordion from '@radix-ui/react-accordion'
import type { ReactNode } from 'react'

type AccordionProps =
  | {
      type?: 'single'
      defaultValue?: string
      value?: string
      onValueChange?: (value: string) => void
      className?: string
      children: ReactNode
    }
  | {
      type: 'multiple'
      defaultValue?: string[]
      value?: string[]
      onValueChange?: (value: string[]) => void
      className?: string
      children: ReactNode
    }

export function Accordion(props: AccordionProps) {
  const { className = 'mt-4 space-y-3', children } = props

  if (props.type === 'multiple') {
    return (
      <RadixAccordion.Root
        type="multiple"
        defaultValue={props.defaultValue}
        value={props.value}
        onValueChange={props.onValueChange}
        className={className}
      >
        {children}
      </RadixAccordion.Root>
    )
  }

  return (
    <RadixAccordion.Root
      type="single"
      collapsible
      defaultValue={props.defaultValue}
      value={props.value}
      onValueChange={props.onValueChange}
      className={className}
    >
      {children}
    </RadixAccordion.Root>
  )
}

interface AccordionItemProps {
  id: string
  badge: ReactNode
  title: string
  subtitle: string
  value?: string
  rightSlot?: ReactNode
  children: ReactNode
}

export function AccordionItem({
  id,
  badge,
  title,
  subtitle,
  value,
  rightSlot,
  children,
}: AccordionItemProps) {
  return (
    <RadixAccordion.Item
      value={id}
      className="overflow-hidden rounded-2xl border border-line bg-surface"
    >
      <RadixAccordion.Header className="flex items-center">
        <RadixAccordion.Trigger className="group flex w-full items-center justify-between gap-4 px-5 py-4 text-left transition-colors hover:bg-white/[0.02] focus-visible:outline-none">
          {/* badge and title with subtitle */}
          <div className="flex min-w-0 items-center gap-4">
            <div className="flex h-11 w-11 shrink-0 items-center justify-center overflow-hidden rounded-xl border border-line text-xs font-bold text-fg-secondary">
              {badge}
            </div>
            <div className="min-w-0">
              <p className="truncate text-sm font-bold text-fg">{title}</p>
              <p className="mt-0.5 truncate text-xs text-fg-muted">{subtitle}</p>
            </div>
          </div>

          {/* current value and rotating '+' icon */}
          <div className="flex shrink-0 items-center gap-4">
            {value && <span className="text-sm font-medium text-accent">{value}</span>}
            <span className="text-xl leading-none text-fg-secondary transition-transform duration-200 group-data-[state=open]:rotate-45">
              +
            </span>
          </div>
        </RadixAccordion.Trigger>
        {rightSlot && <div className="shrink-0 pr-5">{rightSlot}</div>}
      </RadixAccordion.Header>

      <RadixAccordion.Content className="overflow-hidden data-[state=open]:animate-accordion-down data-[state=closed]:animate-accordion-up">
        <div className="border-t border-line px-5 py-4">{children}</div>
      </RadixAccordion.Content>
    </RadixAccordion.Item>
  )
}

export default AccordionItem