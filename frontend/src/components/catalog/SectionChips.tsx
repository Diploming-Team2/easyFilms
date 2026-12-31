import { NavLink } from 'react-router'
import { sections } from '@/lib/sections'

function SectionChips() {
  return (
    <nav aria-label="Розділи" className="-mx-4 flex scrollbar-none gap-2 overflow-x-auto px-4 lg:hidden">
      {sections.map((section) => (
        <NavLink
          key={section.to}
          to={section.to}
          className={({ isActive }) =>
            `shrink-0 rounded-2xl border px-[13px] py-[7px] text-[13px] leading-4 ${
              isActive
                ? 'border-accent bg-accent font-bold text-on-accent'
                : 'border-line bg-field text-fg-subtle'
            }`
          }
        >
          {section.label}
        </NavLink>
      ))}
    </nav>
  )
}

export default SectionChips
