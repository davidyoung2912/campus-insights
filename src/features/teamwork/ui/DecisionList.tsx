import { Link } from 'react-router'
import type { DecisionList as Decisions } from '../../../shared/api/types'
import { formatDate } from '../../../shared/widgets/logic/format'

export function DecisionRows({ items }: { items: Decisions['items'] }) {
  if (items.length === 0) return <p className="muted">No decisions yet.</p>
  return (
    <ul className="plain">
      {items.map((d, i) => (
        <li key={`${d.decidedDate}${d.title}${i}`}>
          <strong>{d.title}</strong>
          <br />
          <span className="muted">{formatDate(d.decidedDate)} · {d.outcomeCode.toLowerCase()} by {d.decidedByName}{d.propertyName ? ` · ${d.propertyName}` : ''}</span>
          {d.detail && <><br />{d.detail}</>}
          {d.actionId && <> <Link to={`/work/actions/${d.actionId}`}>Open the action</Link></>}
        </li>
      ))}
    </ul>
  )
}
