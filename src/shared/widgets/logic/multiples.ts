/** Small multiples: one mini line panel per series over a shared time axis. Pure. Panels share a y scale when every series has the same unit (so heights compare); otherwise each is scaled on its own and says so. */
import { areaPath, categories, linePath, segments, valueAt, xPositions, yScale, type Box, type ChartSeriesInput } from './chart'
import { formatValue, formatVariance, isNumber } from './format'

export interface Panel {
  id: string; name: string; unit: string
  line: string; area: string
  last: { x: number; y: number; text: string; label: string } | null
  change: string | null
  /** "Highest 12 (Jan), lowest 3 (Mar)" for the panel's own text. */
  range: string
  text: string
}
export interface Multiples { panels: Panel[]; shared: boolean; cols: number }

export const MULTIPLES_MIN = 2
export const MULTIPLES_MAX = 9

export function multiplesPanels(series: readonly ChartSeriesInput[], w = 220, h = 90): Multiples | null {
  const live = series.filter((s) => s.points.some((p) => isNumber(p.y)))
  if (live.length < MULTIPLES_MIN || live.length > MULTIPLES_MAX) return null
  const cats = categories(live)
  if (cats.length < 3) return null
  const shared = live.every((s) => (s.unit ?? 'COUNT') === (live[0].unit ?? 'COUNT'))
  const box: Box = { width: w, height: h, left: 6, right: 8, top: 10, bottom: 8 }
  const xs = xPositions(cats.length, box)
  const sharedScale = shared ? yScale(live, box, false) : null
  const label = (c: string | number) => live.flatMap((s) => s.points).find((p) => p.x === c)?.label ?? String(c)
  const panels = live.map((s): Panel => {
    const unit = s.unit ?? 'COUNT'
    const y = sharedScale ?? yScale([s], box, false)
    const vals = cats.map((c) => valueAt(s, c))
    const segs = segments(vals, xs, y.at)
    const present = cats.flatMap((c, i) => (vals[i] === null ? [] : [{ i, c, v: vals[i] as number }]))
    const first = present[0], last = present[present.length - 1]
    const hi = present.reduce((a, p) => (p.v > a.v ? p : a)), lo = present.reduce((a, p) => (p.v < a.v ? p : a))
    const range = `highest ${formatValue(hi.v, unit)} (${label(hi.c)}), lowest ${formatValue(lo.v, unit)} (${label(lo.c)})`
    const change = present.length > 1 ? formatVariance(last.v - first.v, undefined, unit) : null
    return {
      id: s.id, name: s.name, unit,
      line: segs.map(linePath).join(' '),
      area: segs.map((g) => areaPath(g, h - box.bottom)).join(' '),
      last: { x: xs[last.i], y: y.at(last.v), text: formatValue(last.v, unit), label: label(last.c) },
      change, range,
      text: `${s.name}: latest ${formatValue(last.v, unit)} at ${label(last.c)}${change ? `, ${change} since ${label(first.c)}` : ''}; ${range}.`,
    }
  })
  return { panels, shared, cols: panels.length <= 4 ? 2 : 3 }
}
