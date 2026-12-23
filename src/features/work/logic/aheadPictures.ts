import type { Horizon } from '../../../shared/api/types'
import { weekStart } from '../../../shared/visual/logic/dates'
import { dayText, type Mark, type PictureData } from '../../../shared/visual/logic/model'

/** Work ahead as a terrain: a column per duty and week, its height the server's count (docs/visual-pages-plan.md, VP1). */

/** How many items a column's card names before it says there are more (a starting value, untuned). */
export const CELL_ITEMS = 6

export function terrainPicture(horizon: Pick<Horizon, 'load' | 'items' | 'asOf'>): PictureData {
  const load = [...horizon.load].sort((a, b) => a.weekStart.localeCompare(b.weekStart) || a.dutyLabel.localeCompare(b.dutyLabel))
  const current = weekStart(horizon.asOf)
  const marks = load.map((l): Mark => {
    // Late items count in this week, as the server's load does.
    const items = horizon.items.filter((i) => i.dutyCode === l.dutyCode && (weekStart(i.date) === l.weekStart || (l.weekStart === current && weekStart(i.date) < current)))
    const week = dayText(l.weekStart)
    return {
      id: `${l.dutyCode}:${l.weekStart}`, label: `${l.dutyLabel}, week of ${week}`, group: l.dutyLabel, lane: week,
      value: l.count, valueText: String(l.count),
      projected: items.length > 0 && items.every((i) => i.projected),
      detail: [...items.slice(0, CELL_ITEMS).map((i) => `${i.label}, ${dayText(i.date)}`), ...(items.length > CELL_ITEMS ? ['And more in the list'] : [])],
    }
  })
  return { kind: 'terrain', title: 'Load by week and duty', marks }
}
