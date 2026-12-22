import { Link } from 'react-router'
import type { TouchpointItemData } from '../../../shared/api/types'
import { ChevronRight } from '../../../shared/ui/icons'
import { CATEGORY_LABELS, duePhrase, isOverdue, KIND_LABELS, STATUS_LABELS, statusTone } from '../domain/touchpointView'
import { FALLBACK_KIND_ICON, KIND_ICONS } from './touchpointIcons'

/** One touchpoint in a list: what it is, its title, when it is due and where it stands. The whole row opens it. */
export function TouchpointRow({ item }: { item: TouchpointItemData }) {
  const Icon = KIND_ICONS[item.kind] ?? FALLBACK_KIND_ICON
  const due = duePhrase(item.daysToDue)
  const overdue = isOverdue(item)
  return (
    <li>
      <Link to={`/living/updates/${item.id}`} className="card living-update" data-unseen={item.unseen ? 'true' : undefined}>
        <Icon aria-hidden="true" className="living-update__icon" />
        <span className="living-update__text">
          <strong>{item.title}</strong>
          <span className="muted">
            {KIND_LABELS[item.kind] ?? item.kind}
            {item.category === 'URGENT' ? ` · ${CATEGORY_LABELS.URGENT}` : ''}
            {due && item.needsYou ? ` · ${due}` : ''}
            {item.replacedById ? ' · Replaced' : item.pastRelevance ? ' · No longer current' : ''}
          </span>
        </span>
        {overdue && <span className="badge badge--bad">Overdue</span>}
        <span className={`badge badge--${statusTone(item.status)}`}>{STATUS_LABELS[item.status] ?? item.status}</span>
        <ChevronRight aria-hidden="true" className="living-update__go" />
      </Link>
    </li>
  )
}
