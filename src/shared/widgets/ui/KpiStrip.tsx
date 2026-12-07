import type { KpiCardData } from '../../api/types'
import { KpiCard } from './KpiCard'

/** A row of cards: one column on a phone, two on a tablet, up to four on a desktop. */
export function KpiStrip({ cards, now, label }: { cards: readonly KpiCardData[]; now: number; label?: string }) {
  return (
    <ul className="kpi-strip" aria-label={label ?? 'Key figures'}>
      {cards.map((c) => <li key={c.key}><KpiCard card={c} now={now} /></li>)}
    </ul>
  )
}
