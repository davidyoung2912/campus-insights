import { CircleAlert, TriangleAlert, Info } from '../../ui/icons'
import { formatAge, formatValue, isNumber } from '../logic/format'
import type { ActionSummary, ExceptionSummary } from '../../api/types'

const SEVERITY: Readonly<Record<string, { tone: 'bad' | 'watch' | 'info'; label: string; icon: typeof Info }>> = {
  CRITICAL: { tone: 'bad', label: 'Critical', icon: CircleAlert },
  HIGH: { tone: 'bad', label: 'High', icon: CircleAlert },
  MEDIUM: { tone: 'watch', label: 'Medium', icon: TriangleAlert },
  LOW: { tone: 'info', label: 'Low', icon: Info },
}
const words = (code: string) => code.replaceAll('_', ' ').toLowerCase().replace(/^./, (c) => c.toUpperCase())

/** Exceptions needing attention, worst first as the server sent them. Severity is a labelled badge with an icon. */
export function ExceptionList({ title, items, now, headingLevel = 3 }: { title: string; items: readonly ExceptionSummary[]; now: number; headingLevel?: 2 | 3 }) {
  const Heading = `h${headingLevel}` as 'h2' | 'h3'
  return (
    <section className="item-list">
      <Heading className="chart__title">{title}</Heading>
      <ul>
        {items.map((e) => {
          const sev = SEVERITY[e.severityCode.toUpperCase()] ?? { tone: 'info' as const, label: words(e.severityCode), icon: Info }
          return (
            <li key={e.exceptionId} className="item">
              <p className="item__title">{e.title}</p>
              <p className="item__meta">
                <span className={`badge badge--${sev.tone}`}><sev.icon aria-hidden="true" /> {sev.label}</span>
                <span className="badge badge--neutral">{words(e.statusCode)}</span>
                {e.propertyName && <span>{e.propertyName}</span>}
                {e.detectedAtUtc && <span className="muted">Found {formatAge(e.detectedAtUtc, now)}</span>}
                {isNumber(e.estimatedExposure) && <span>Exposure {formatValue(e.estimatedExposure, 'CURRENCY')}</span>}
              </p>
            </li>
          )
        })}
      </ul>
    </section>
  )
}

/** Actions assigned and due. Overdue is written as a word with an icon. */
export function ActionQueue({ title, items, headingLevel = 3 }: { title: string; items: readonly ActionSummary[]; headingLevel?: 2 | 3 }) {
  const Heading = `h${headingLevel}` as 'h2' | 'h3'
  return (
    <section className="item-list">
      <Heading className="chart__title">{title}</Heading>
      <ul>
        {items.map((a) => (
          <li key={a.actionId} className="item">
            <p className="item__title">{a.title}</p>
            <p className="item__meta">
              {a.isOverdue && <span className="badge badge--bad"><CircleAlert aria-hidden="true" /> Overdue</span>}
              <span className="badge badge--neutral">{words(a.priorityCode)} priority</span>
              <span className="badge badge--neutral">{words(a.statusCode)}</span>
              {a.propertyName && <span>{a.propertyName}</span>}
              {a.assignedToName && <span className="muted">{a.assignedToName}</span>}
              {a.dueDate && <span className="muted">Due {a.dueDate}</span>}
            </p>
          </li>
        ))}
      </ul>
    </section>
  )
}
