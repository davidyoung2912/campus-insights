/** Slope chart geometry: two series (before and after, budget and actual, this term and last) joined per category by a line, on one shared scale. Pure. */
import type { ChartSeriesInput } from './chart'
import { categories, valueAt } from './chart'
import { spreadY } from './chartAnnotate'
import { formatValue, formatVariance } from './format'

export type SlopeDirection = 'up' | 'down' | 'flat'
export interface SlopeRow { label: string; a: number; b: number; ya: number; yb: number; labelYa: number; labelYb: number; direction: SlopeDirection; change: string; text: string; route?: string }
export interface Slope { rows: SlopeRow[]; skipped: string[]; aName: string; bName: string; unit: string }

/** A change under this share of the larger value counts as flat. Starting value (untuned). */
export const SLOPE_FLAT = 0.005
export const SLOPE_LABEL_GAP = 14

/** Needs exactly two series on the same unit. A category missing either value is left out and named in `skipped` (never drawn as zero). */
export function slope(series: readonly ChartSeriesInput[], height: number, top = 24, bottom = 12): Slope | null {
  if (series.length !== 2) return null
  const [A, B] = series
  const unit = A.unit ?? 'COUNT'
  if ((B.unit ?? 'COUNT') !== unit) return null
  const pairs = categories(series).flatMap((c) => {
    const a = valueAt(A, c), b = valueAt(B, c)
    const p = [...A.points, ...B.points].find((q) => q.x === c)
    return [{ c, a, b, label: p?.label ?? String(c), route: p?.route }]
  })
  const ok = pairs.filter((p): p is typeof p & { a: number; b: number } => p.a !== null && p.b !== null)
  if (ok.length < 2) return null
  const all = ok.flatMap((p) => [p.a, p.b])
  const lo = Math.min(...all), hi = Math.max(...all)
  const y = (v: number) => (hi === lo ? (top + height - bottom) / 2 : top + (height - top - bottom) * (1 - (v - lo) / (hi - lo)))
  const ya = ok.map((p) => y(p.a)), yb = ok.map((p) => y(p.b))
  const la = spreadY(ya, top, height - bottom, SLOPE_LABEL_GAP), lb = spreadY(yb, top, height - bottom, SLOPE_LABEL_GAP)
  const rows = ok.map((p, i): SlopeRow => {
    const d = p.b - p.a
    const direction: SlopeDirection = Math.abs(d) <= Math.max(Math.abs(p.a), Math.abs(p.b)) * SLOPE_FLAT ? 'flat' : d > 0 ? 'up' : 'down'
    const change = formatVariance(d, undefined, unit)
    return { label: p.label, a: p.a, b: p.b, ya: ya[i], yb: yb[i], labelYa: la[i], labelYb: lb[i], direction, change, text: `${p.label}: ${formatValue(p.a, unit)} to ${formatValue(p.b, unit)} (${direction === 'flat' ? 'level' : change}).`, route: p.route }
  })
  return { rows, skipped: pairs.filter((p) => p.a === null || p.b === null).map((p) => p.label), aName: A.name, bName: B.name, unit }
}
