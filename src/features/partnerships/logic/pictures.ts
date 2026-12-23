/** The pictures of Partners (docs/visual-pages-plan.md, VI5). Each says only what its response said. */
import { GAUGE_ITEMS, numberOf, textOf, type Row } from '../../../domain/pictures'
import type { PictureData } from '../../../shared/visual/logic/model'

/** The most obligations the dial carries. A starting value, untuned. */
export const DIAL_MARKS = 16

/** Open obligations round the year by their due date. */
export function obligationDial(rows: readonly Row[]): PictureData {
  return {
    kind: 'dial', title: `Open obligations round the year, up to ${DIAL_MARKS}`,
    marks: rows.slice(0, DIAL_MARKS).map((r, i) => {
      const state = textOf(r, 'state')
      return {
        id: `obligation-${i}`, label: `${textOf(r, 'agreement')}: ${textOf(r, 'obligation')}`, date: textOf(r, 'due'), stateText: state,
        state: state === 'Overdue' ? 'bad' as const : state === 'Due soon' ? 'watch' as const : 'next' as const,
      }
    }),
  }
}

/** Complete of due in the period, one gauge per agreement, both counts as sent. */
export function deliveryGauges(rows: readonly Row[]): PictureData {
  return {
    kind: 'gauge', title: `Obligations complete of those due in the period, up to ${GAUGE_ITEMS} agreements`, limitWord: 'due',
    marks: rows.flatMap((r, i) => {
      const due = numberOf(r, 'due'), completed = numberOf(r, 'completed')
      return due && completed !== null
        ? [{ id: `agreement-${i}`, label: `${textOf(r, 'agreement')}, ${textOf(r, 'property')}`, value: completed, valueText: `${completed} complete`, target: due, targetText: String(due), state: (numberOf(r, 'overdue') ?? 0) > 0 ? 'bad' as const : 'good' as const }]
        : []
    }).slice(0, GAUGE_ITEMS),
  }
}
