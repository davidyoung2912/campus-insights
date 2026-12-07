/** A tile map of ranking items grouped by region: one hexagon per property, shaded by its value. Not geographic (the data holds no coordinates), and it says so. Pure. */
import { formatValue, isNumber } from './format'

export const HEX_R = 24
export const MAP_MIN_ITEMS = 3

export interface MapItem { label: string; value: number | null; unit: string; route?: string }
export interface Hex { cx: number; cy: number; label: string; value: number | null; shown: string; level: number | null; route?: string; text: string; points: string }
export interface MapGroup { region: string; hexes: Hex[]; width: number; height: number }

const hexPoints = (cx: number, cy: number, r: number) => Array.from({ length: 6 }, (_, i) => { const a = (Math.PI / 180) * (60 * i - 30); return `${Math.round((cx + r * Math.cos(a)) * 10) / 10},${Math.round((cy + r * Math.sin(a)) * 10) / 10}` }).join(' ')

/** Groups items by the region `regionOf` returns (items with none go to "Other"), regions in the order first seen, and lays each group's hexagons in offset rows. Shade is the value's place between the lowest and highest present value across all items (darker is higher); a missing value is an outline. */
export function portfolioMap(items: readonly MapItem[], regionOf: (item: MapItem) => string | undefined): MapGroup[] {
  const vals = items.map((i) => i.value).filter(isNumber)
  const lo = vals.length ? Math.min(...vals) : 0
  const hi = vals.length ? Math.max(...vals) : 0
  const groups = new Map<string, MapItem[]>()
  for (const it of items) { const r = regionOf(it) ?? 'Other'; groups.set(r, [...(groups.get(r) ?? []), it]) }
  const dx = Math.sqrt(3) * HEX_R, dy = 1.5 * HEX_R
  return [...groups].map(([region, list]) => {
    const perRow = Math.max(1, Math.ceil(Math.sqrt(list.length * 1.4)))
    const hexes = list.map((it, i): Hex => {
      const row = Math.floor(i / perRow), col = i % perRow
      const cx = HEX_R + (row % 2 ? dx / 2 : 0) + col * dx + 2, cy = HEX_R + row * dy + 2
      const v = isNumber(it.value) ? it.value : null
      const shown = v === null ? 'n/a' : formatValue(v, it.unit, { compact: true })
      return { cx, cy, label: it.label, value: v, shown, level: v === null ? null : hi === lo ? 0.5 : (v - lo) / (hi - lo), route: it.route, text: `${it.label}: ${v === null ? 'no value' : formatValue(v, it.unit)}`, points: hexPoints(cx, cy, HEX_R - 1.5) }
    })
    const rows = Math.ceil(list.length / perRow)
    return { region, hexes, width: Math.ceil(perRow * dx + dx / 2 + 4), height: Math.ceil(HEX_R * 2 + (rows - 1) * dy + 4) }
  })
}
