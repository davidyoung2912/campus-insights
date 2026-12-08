import { useEffect } from 'react'
import type { KpiCardData } from '../../api/types'
import { pageFigures } from '../../tools/pageFigures'
import { KpiCard } from './KpiCard'

/** A row of cards: one column on a phone, two on a tablet, up to four on a desktop. */
export function KpiStrip({ cards, now, label }: { cards: readonly KpiCardData[]; now: number; label?: string }) {
  // The tool drawer reads the figures that are on screen.
  useEffect(() => pageFigures.report({ cards }), [cards])
  return (
    <ul className="kpi-strip" aria-label={label ?? 'Key figures'}>
      {cards.map((c, i) => <li key={c.key} style={{ ['--i' as string]: i }}><KpiCard card={c} now={now} /></li>)}
    </ul>
  )
}
