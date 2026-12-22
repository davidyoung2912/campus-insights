import type { PublicationData } from '../../api/types'
import { formatDate } from '../../widgets/logic/format'

/** One thing said outward, as the other side reads it: the same component for the preview, the staff history and the owner. */
export function PublicationBody({ item }: { item: PublicationData }) {
  return (
    <>
      <p className="item__meta">
        <strong>{item.fromName}</strong>
        <span>{formatDate(item.atUtc.slice(0, 10))}</span>
        {item.replyBy && <span>Reply by {formatDate(item.replyBy)}</span>}
        {item.asOfDate && <span>Figures as of {formatDate(item.asOfDate)}</span>}
        {item.acknowledgedAtUtc && <span>Acknowledged by {item.acknowledgedByName}</span>}
      </p>
      {item.title && <p className="item__title">{item.title}</p>}
      <p className={item.withdrawn ? 'muted' : undefined}>{item.text}</p>
      {item.columns && item.rows && (
        <div className="table-scroll">
          <table>
            <thead><tr>{item.columns.map((c, i) => <th key={i} scope="col">{c}</th>)}</tr></thead>
            <tbody>{item.rows.map((r, i) => <tr key={i}>{r.map((v, j) => <td key={j}>{v}</td>)}</tr>)}</tbody>
          </table>
        </div>
      )}
      {item.notes.length > 0 && (
        <ul className="plain" aria-label="Questions and answers">
          {item.notes.map((n, i) => <li key={i}><strong>{n.fromName}</strong> on {formatDate(n.atUtc.slice(0, 10))}: {n.text}</li>)}
        </ul>
      )}
    </>
  )
}
