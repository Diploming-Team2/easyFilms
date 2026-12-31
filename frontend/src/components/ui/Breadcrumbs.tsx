import { Fragment } from 'react'
import { Link } from 'react-router'

interface BreadcrumbItem {
  label: string
  to?: string
}

interface BreadcrumbsProps {
  items: BreadcrumbItem[]
}

function Breadcrumbs({ items }: BreadcrumbsProps) {
  return (
    <nav aria-label="Breadcrumb" className="flex items-center gap-2 text-sm text-fg-muted">
      {items.map((item, index) => (
        <Fragment key={item.label}>
          {index > 0 && <span>›</span>}
          {item.to ? (
            <Link to={item.to} className="transition-colors hover:text-fg">
              {item.label}
            </Link>
          ) : (
            <span className="text-fg-secondary">{item.label}</span>
          )}
        </Fragment>
      ))}
    </nav>
  )
}

export default Breadcrumbs