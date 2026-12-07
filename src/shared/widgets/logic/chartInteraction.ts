/** Pointer, touch and keyboard maths for interactive charts, and the readout text. Pure: the chart component only wires events to these. */
import { formatValue } from './format'
import { valueAt, type Box, type ChartSeriesInput } from './chart'

/** Index of the position nearest to `x` (viewBox units), or null when there are none. Used for lines and areas. */
export function nearestIndex(x: number, xs: readonly number[]): number | null {
  if (!xs.length) return null
  let best = 0
  for (let i = 1; i < xs.length; i++) if (Math.abs(xs[i] - x) < Math.abs(xs[best] - x)) best = i
  return best
}

/** Index of the equal-width band under `x`, or null outside the plot area. Used for bars. */
export function bandIndex(x: number, box: Box, count: number): number | null {
  const w = box.width - box.left - box.right
  if (count < 1 || x < box.left || x > box.left + w) return null
  return Math.min(count - 1, Math.floor(((x - box.left) / w) * count))
}

/** Converts a client x to viewBox units, given the element's on-screen left edge and width. */
export function toViewX(clientX: number, rectLeft: number, rectWidth: number, viewWidth: number): number {
  return rectWidth > 0 ? ((clientX - rectLeft) / rectWidth) * viewWidth : 0
}

/** Next index for a key, clamped to the ends (no wrap, so the ends are felt). Returns null for a key the chart does not use. */
export function stepIndex(current: number | null, key: string, count: number): number | null {
  if (count < 1) return null
  const last = count - 1
  switch (key) {
    case 'ArrowRight': case 'ArrowDown': return current === null ? 0 : Math.min(last, current + 1)
    case 'ArrowLeft': case 'ArrowUp': return current === null ? last : Math.max(0, current - 1)
    case 'Home': return 0
    case 'End': return last
    default: return null
  }
}

/** Series ids currently hidden. Hiding the last visible series is refused, so the chart is never blank by accident. */
export function toggleSeries(hidden: ReadonlySet<string>, id: string, allIds: readonly string[]): Set<string> {
  const next = new Set(hidden)
  if (next.has(id)) { next.delete(id); return next }
  const stillShown = allIds.filter((x) => x !== id && !next.has(x))
  if (!stillShown.length) return next
  next.add(id)
  return next
}

/** Drops hidden ids that no longer name a series (the data changed). */
export const reconcileHidden = (hidden: ReadonlySet<string>, allIds: readonly string[]): Set<string> => new Set([...hidden].filter((id) => allIds.includes(id)))

/** What the pointer does: hover only previews; a tap or Enter pins the readout so a phone can keep it. Tapping the pinned point unpins. */
export function pinNext(pinned: number | null, tapped: number | null): number | null {
  return tapped === null || tapped === pinned ? null : tapped
}

export interface ReadoutRow { seriesId: string; name: string; value: string }
export interface Readout { title: string; rows: ReadoutRow[]; asOf?: string; text: string }

/**
 * The readout for one category: its label, then one row per visible series. A missing value says "No value" (never 0). `text` is the same
 * content as one sentence, for the polite live region.
 */
export function readoutAt(series: readonly ChartSeriesInput[], cats: readonly (string | number)[], index: number, hidden: ReadonlySet<string>, asOf?: string): Readout | null {
  const c = cats[index]
  if (c === undefined) return null
  const title = series.flatMap((s) => s.points).find((p) => p.x === c)?.label ?? String(c)
  const rows = series.filter((s) => !hidden.has(s.id)).map((s) => {
    const v = valueAt(s, c)
    return { seriesId: s.id, name: s.name, value: v === null ? 'No value' : formatValue(v, s.unit ?? 'COUNT') }
  })
  const text = `${title}. ${rows.map((r) => `${r.name}: ${r.value}`).join('. ')}.${asOf ? ` As of ${asOf}.` : ''}`
  return { title, rows, ...(asOf ? { asOf } : {}), text }
}
