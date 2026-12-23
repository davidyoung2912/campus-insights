/** The pictures of Legal (docs/visual-pages-plan.md, VI5). Each says only what its response said. */
import { GAUGE_ITEMS, RAIL_ITEMS, numberOf, textOf, type Row } from '../../../domain/pictures'
import type { PictureData } from '../../../shared/visual/logic/model'

/** The earliest open obligations by due date. Dates and states only, as the page says. */
export function dueRail(rows: readonly Row[]): PictureData {
  return {
    kind: 'rail', title: `Open obligations by due date, the earliest ${RAIL_ITEMS}`,
    marks: rows.slice(0, RAIL_ITEMS).map((r, i) => {
      const state = textOf(r, 'state')
      return {
        id: `obligation-${i}`, label: textOf(r, 'obligation'), date: textOf(r, 'due'), stateText: state, detail: [textOf(r, 'vehicle')],
        state: state === 'Overdue' ? 'bad' as const : state === 'Due soon' ? 'watch' as const : 'next' as const,
      }
    }),
  }
}

export function vehicleGauges(rows: readonly Row[]): PictureData {
  return {
    kind: 'gauge', title: `Obligations complete of those due to date, up to ${GAUGE_ITEMS} vehicles`, limitWord: 'due',
    marks: rows.flatMap((r, i) => {
      const due = numberOf(r, 'due'), completed = numberOf(r, 'completed')
      return due && completed !== null
        ? [{ id: `vehicle-${i}`, label: textOf(r, 'vehicle'), value: completed, valueText: `${completed} complete`, target: due, targetText: String(due), state: (numberOf(r, 'overdue') ?? 0) > 0 ? 'bad' as const : 'good' as const }]
        : []
    }).slice(0, GAUGE_ITEMS),
  }
}
