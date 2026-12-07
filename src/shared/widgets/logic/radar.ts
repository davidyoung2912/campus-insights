/** Radar (profile) geometry: each category is an axis, each series a polygon, all on one zero-based scale. Pure. A series with a missing axis value draws its points but no filled shape (never zero). */
import { categories, niceTicks, valueAt, type ChartSeriesInput } from './chart'
import { formatValue, isNumber } from './format'

export const RADAR_MIN_AXES = 3
export const RADAR_MAX_AXES = 8
export const RADAR_MAX_SERIES = 5

export interface RadarAxis { label: string; x: number; y: number; lx: number; ly: number; anchor: 'start' | 'middle' | 'end' }
export interface RadarShape { id: string; name: string; points: { x: number; y: number; value: number | null; label: string }[]; polygon: string | null; text: string }
export interface Radar { axes: RadarAxis[]; rings: { value: number; polygon: string; text: string }[]; shapes: RadarShape[]; max: number; cx: number; cy: number }

const round = (n: number) => Math.round(n * 100) / 100

/** Returns null unless there are 3 to 8 axes and 1 to 5 series, all non-negative and on one unit (a polygon over mixed units means nothing). */
export function radar(series: readonly ChartSeriesInput[], size: number, margin = 64): Radar | null {
  const live = series.filter((s) => s.points.some((p) => isNumber(p.y)))
  const cats = categories(live)
  if (live.length < 1 || live.length > RADAR_MAX_SERIES || cats.length < RADAR_MIN_AXES || cats.length > RADAR_MAX_AXES) return null
  const unit = live[0].unit ?? 'COUNT'
  if (live.some((s) => (s.unit ?? 'COUNT') !== unit)) return null
  const vals = live.flatMap((s) => cats.map((c) => valueAt(s, c))).filter(isNumber)
  if (vals.some((v) => v < 0)) return null
  const ticks = niceTicks(0, Math.max(...vals, 0.0001), 5).filter((t) => t >= 0)
  const max = ticks[ticks.length - 1] || 1
  const cx = size / 2, cy = size / 2, R = size / 2 - margin
  const angle = (i: number) => -Math.PI / 2 + (i * 2 * Math.PI) / cats.length
  const at = (i: number, f: number) => ({ x: round(cx + Math.cos(angle(i)) * R * f), y: round(cy + Math.sin(angle(i)) * R * f) })
  const label = (c: string | number) => live.flatMap((s) => s.points).find((p) => p.x === c)?.label ?? String(c)
  const axes = cats.map((c, i): RadarAxis => {
    const e = at(i, 1), l = at(i, 1 + 14 / R)
    const cos = Math.cos(angle(i))
    return { label: label(c), x: e.x, y: e.y, lx: l.x, ly: l.y, anchor: Math.abs(cos) < 0.2 ? 'middle' : cos > 0 ? 'start' : 'end' }
  })
  const rings = ticks.filter((t) => t > 0).map((t) => ({ value: t, polygon: cats.map((_, i) => { const p = at(i, t / max); return `${p.x},${p.y}` }).join(' '), text: formatValue(t, unit, { compact: true }) }))
  const shapes = live.map((s): RadarShape => {
    const points = cats.map((c, i) => { const v = valueAt(s, c); const p = at(i, v === null ? 0 : v / max); return { ...p, value: v, label: label(c) } })
    const complete = points.every((p) => p.value !== null)
    return { id: s.id, name: s.name, points, polygon: complete ? points.map((p) => `${p.x},${p.y}`).join(' ') : null, text: `${s.name}: ${points.map((p) => `${p.label} ${p.value === null ? 'no value' : formatValue(p.value, unit)}`).join(', ')}.` }
  })
  return { axes, rings, shapes, max, cx, cy }
}
