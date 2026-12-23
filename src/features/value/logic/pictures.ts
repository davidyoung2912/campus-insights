import type { ValueQuarter } from '../../../shared/api/types'
import type { Mark, PictureData } from '../../../shared/visual/logic/model'
import { formatValue } from '../../../shared/widgets/logic/format'

/** The record as two sets of stairs (docs/visual-pages-plan.md, VI1): counts, and money. Measured and estimated are separate flights and are never added. */

type Flight = readonly [group: string, pick: (q: ValueQuarter) => number | null, text: (n: number) => string]

const stairs = (title: string, quarters: readonly ValueQuarter[], flights: readonly Flight[]): PictureData => ({
  kind: 'stairs', title,
  marks: flights.flatMap(([group, pick, text]) => quarters.flatMap((q): Mark[] => {
    const value = pick(q)
    return value === null ? [] : [{ id: `${group}-${q.quarter}`, label: `${group}, ${q.quarter}`, group, lane: q.quarter, value, valueText: text(value) }]
  })),
})

export const countStairs = (quarters: readonly ValueQuarter[]): PictureData =>
  stairs('Findings found and acted on, by quarter', quarters, [['Found', (q) => q.found, String], ['Acted on', (q) => q.acted, String]])

/** A quarter with no finding of a basis has no step for it: that is not zero money. */
export function moneyStairs(quarters: readonly ValueQuarter[]): PictureData {
  const money = (n: number) => formatValue(n, 'CURRENCY', { compact: true })
  return stairs('Measured and estimated, by quarter', quarters, [['Measured', (q) => (q.measuredCount ? q.measuredAmount : null), money], ['Estimated', (q) => (q.estimatedCount ? q.estimatedAmount : null), money]])
}
