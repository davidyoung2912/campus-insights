/** A tile map of ranking items grouped by region: one labelled tile per property, shaded by its value. Not geographic (the data holds no coordinates), and it says so. Pure. */
import { formatValue, isNumber } from './format'

export const MAP_MIN_ITEMS = 3

export interface MapItem { label: string; value: number | null; unit: string; route?: string }
export interface Tile { label: string; value: number | null; shown: string; level: number | null; route?: string; text: string }
export interface MapGroup { region: string; tiles: Tile[] }

/** Groups items by the region `regionOf` returns (items with none go to "Other"), regions in the order first seen. Shade is the value's place between the lowest and highest present value across all items (darker is higher); a missing value is an outline. */
export function portfolioMap(items: readonly MapItem[], regionOf: (item: MapItem) => string | undefined): MapGroup[] {
  const vals = items.map((i) => i.value).filter(isNumber)
  const lo = vals.length ? Math.min(...vals) : 0
  const hi = vals.length ? Math.max(...vals) : 0
  const groups = new Map<string, Tile[]>()
  for (const it of items) {
    const region = regionOf(it) ?? 'Other'
    const v = isNumber(it.value) ? it.value : null
    const shown = v === null ? 'No value' : formatValue(v, it.unit, { compact: true })
    const level = v === null ? null : hi === lo ? 0.5 : (v - lo) / (hi - lo)
    const tile: Tile = { label: it.label, value: v, shown, level, route: it.route, text: `${it.label}: ${v === null ? 'no value' : formatValue(v, it.unit)}` }
    groups.set(region, [...(groups.get(region) ?? []), tile])
  }
  return [...groups].map(([region, tiles]) => ({ region, tiles }))
}
