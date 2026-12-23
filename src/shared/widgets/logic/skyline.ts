import type { Mark, PictureData } from '../../visual/logic/model'
import type { RankingItem } from './adapt'
import { formatValue, isNumber } from './format'
import { MAP_MIN_ITEMS } from './portfolioMap'

/** A ranking of properties as towers grouped by region (docs/visual-pages-plan.md, VP1). Heights start at zero, so a ranking with a negative value is not drawn. */

export interface TowerProperty { propertyId: string; propertyCode: string; regionName?: string; rentableBeds?: number | null }

export function skylinePicture(title: string, items: readonly RankingItem[], propertyOf: (item: RankingItem) => TowerProperty | undefined, asOf?: string): PictureData | null {
  const placed = items.filter((i) => propertyOf(i)?.regionName)
  if (placed.length < MAP_MIN_ITEMS || new Set(items.map((i) => i.unit)).size !== 1) return null
  if (items.some((i) => isNumber(i.value) && i.value < 0)) return null
  const marks = items.map((i): Mark => {
    const p = propertyOf(i)
    return {
      id: p?.propertyId ?? i.label, label: p?.propertyCode ?? i.label, group: p?.regionName ?? 'Other',
      value: i.value, valueText: isNumber(i.value) ? formatValue(i.value, i.unit, { compact: true }) : 'No value', hidden: !isNumber(i.value),
      ...(i.route ? { href: i.route } : {}),
      ...(p?.rentableBeds ? { footprint: p.rentableBeds } : {}),
      detail: [i.label, ...(i.note ? [i.note] : []), ...(p?.rentableBeds ? [`${p.rentableBeds} rentable beds`] : [])],
    }
  })
  return { kind: 'skyline', title, marks, ...(asOf ? { today: asOf.slice(0, 10) } : {}) }
}
