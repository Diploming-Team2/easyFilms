import type { ReactNode } from 'react'

interface MediaRowProps {
  title: string
  children: ReactNode
}

function MediaRow({ title, children }: MediaRowProps) {
  return (
    <section>
      <div className="flex items-center justify-between lg:items-baseline">
        <h2 className="text-xl leading-6 font-bold lg:text-[22px] lg:leading-[27px]">{title}</h2>
        <button type="button" className="text-sm leading-[17px] text-fg-muted transition-colors hover:text-fg">
          Усі
        </button>
      </div>
      <div className="-mx-4 mt-3 flex scrollbar-none gap-3 overflow-x-auto px-4 lg:mx-0 lg:mt-3.5 lg:scrollbar-thin lg:gap-4 lg:px-0">
        {children}
      </div>
    </section>
  )
}

export default MediaRow
