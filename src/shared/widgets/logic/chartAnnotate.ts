/** Text that sits on the plot itself: labels at the end of each line (instead of a legend lookup) and flags on the peak and the low. Pure geometry. */
import { categories, valueAt, type ChartSeriesInput } from './chart'
import { isNumber } from './format'

export interface EndLabelInput { id: string; name: string; y: number | null }
export interface EndLabel { id: string; text: string; y: number }

export const END_LABEL_CHARS = 10
export const END_LABEL_GAP = 13

const clip = (t: string, n: number) => (t.length > n ? `${t.slice(0, n - 1)}…` : t)

/** One label per series that has a last value, placed at that value's height, then pushed apart so labels never overlap and kept between `top` and `bottom`. */
export function endLabels(items: readonly EndLabelInput[], top: number, bottom: number, gap = END_LABEL_GAP): EndLabel[] {
  const live = items.flatMap((i) => (i.y === null || !isNumber(i.y) ? [] : [{ id: i.id, text: clip(i.name, END_LABEL_CHARS), y: i.y }])).sort((a, b) => a.y - b.y)
  for (let i = 0; i < live.length; i++) live[i].y = Math.max(top, i === 0 ? live[i].y : Math.max(live[i].y, live[i - 1].y + gap))
  for (let i = live.length - 1; i >= 0; i--) {
    const limit = i === live.length - 1 ? bottom : live[i + 1].y - gap
    if (live[i].y > limit) live[i].y = limit
  }
  return live
}

export interface Extreme { index: number; label: string; value: number }

/** The highest and lowest present values of one series, for flags on the line. None when there are fewer than four values or the series is flat. */
export function extremes(series: ChartSeriesInput | undefined): { peak: Extreme; low: Extreme } | null {
  if (!series) return null
  const cats = categories([series])
  const pts = cats.flatMap((c, index) => { const v = valueAt(series, c); return v === null ? [] : [{ index, label: series.points.find((p) => p.x === c)?.label ?? String(c), value: v }] })
  if (pts.length < 4) return null
  const peak = pts.reduce((a, p) => (p.value > a.value ? p : a))
  const low = pts.reduce((a, p) => (p.value < a.value ? p : a))
  return peak.value === low.value ? null : { peak, low }
}

/** Spreads positions apart so neighbours are at least `gap` apart, inside [top, bottom], keeping the input order. Used for labels that would otherwise sit on top of each other. */
export function spreadY(ys: readonly number[], top: number, bottom: number, gap: number): number[] {
  const order = ys.map((y, i) => ({ y, i })).sort((a, b) => a.y - b.y)
  for (let k = 0; k < order.length; k++) order[k].y = Math.max(top, k === 0 ? order[k].y : Math.max(order[k].y, order[k - 1].y + gap))
  for (let k = order.length - 1; k >= 0; k--) { const limit = k === order.length - 1 ? bottom : order[k + 1].y - gap; if (order[k].y > limit) order[k].y = limit }
  const out = new Array<number>(ys.length)
  for (const o of order) out[o.i] = o.y
  return out
}
