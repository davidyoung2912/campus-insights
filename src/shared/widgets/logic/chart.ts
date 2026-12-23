/** Chart geometry and text alternatives, with no drawing. A missing value (null) is a gap in a line and an absent bar: never zero. */
import { formatValue, isNumber } from './format'
import { MORE_NOUN, type MoreFormKind } from './formsMore'
import type { PictureFormKind } from './pictureForms'

/** Kinds drawn on the shared x/y plot. */
export type PlotKind = 'LINE' | 'AREA' | 'BAR' | 'STACKED_BAR' | 'STACKED_AREA'
export type ChartKind = PlotKind | 'FUNNEL' | 'HBAR' | 'DONUT' | 'HEATMAP' | 'TREEMAP' | 'SANKEY' | 'SCATTER' | 'BULLET' | 'SLOPE' | 'MULTIPLES' | 'RADAR' | 'CALENDAR' | 'PARETO' | 'CONTROL' | 'RANGE' | 'TIMELINE' | 'GRID' | 'STATUS' | 'STACK' | 'WATERFALL' | MoreFormKind | PictureFormKind

/** A step from one point to another: what a task waits for, where work went next, or what makes a figure up. `related` marks an association that is not part of a sum. */
export interface PointLink { to: string; value?: number | null; related?: boolean }
/** `size`, `group`, the quartiles, the plan position and the links are read by the forms that need them (formsMore.ts); every one is worked out by the server. */
export interface ChartPointInput {
  x: string | number; y: number | null | undefined; label?: string; target?: number | null; route?: string; low?: number | null; high?: number | null
  size?: number | null; group?: string; q1?: number | null; q3?: number | null; outliers?: readonly number[]; px?: number | null; py?: number | null; links?: readonly PointLink[]
}
/** `xUnit` is the unit of the across axis on a scatter when it differs from `unit` (the up axis). */
export interface ChartSeriesInput { id: string; name: string; unit?: string; xUnit?: string; points: readonly ChartPointInput[] }

export interface Box { width: number; height: number; left: number; right: number; top: number; bottom: number }

/** Round tick values covering [min, max]: 1, 2, 5 times a power of ten. */
export function niceTicks(min: number, max: number, count = 5): number[] {
  if (!isNumber(min) || !isNumber(max)) return [0, 1]
  if (min === max) { const pad = Math.abs(min) || 1; min -= pad; max += pad }
  const raw = (max - min) / Math.max(1, count - 1)
  const pow = 10 ** Math.floor(Math.log10(raw))
  const f = raw / pow
  const step = (f <= 1 ? 1 : f <= 2 ? 2 : f <= 5 ? 5 : 10) * pow
  const start = Math.floor(min / step) * step
  const out: number[] = []
  for (let v = start; v < max + step * 0.999; v += step) out.push(Math.round(v / step) * step)
  return out
}

export interface YScale { ticks: number[]; min: number; max: number; at: (v: number) => number }

/** A y scale over every value in the series (and targets). Bars and areas start at zero; lines may start near the data. */
export function yScale(series: readonly ChartSeriesInput[], box: Box, fromZero: boolean): YScale {
  const vals = series.flatMap((s) => s.points.flatMap((p) => [p.y, p.target])).filter(isNumber)
  let lo = vals.length ? Math.min(...vals) : 0
  let hi = vals.length ? Math.max(...vals) : 1
  if (fromZero) { lo = Math.min(0, lo); hi = Math.max(0, hi) }
  const ticks = niceTicks(lo, hi)
  const min = ticks[0]
  const max = ticks[ticks.length - 1]
  const h = box.height - box.top - box.bottom
  return { ticks, min, max, at: (v) => box.top + h - ((v - min) / (max - min || 1)) * h }
}

/** x positions for a shared category axis: the first series' categories, or the union in first-seen order. */
export function categories(series: readonly ChartSeriesInput[]): (string | number)[] {
  const seen = new Set<string | number>()
  for (const s of series) for (const p of s.points) seen.add(p.x)
  return [...seen]
}

export const valueAt = (s: ChartSeriesInput, x: string | number): number | null => {
  const p = s.points.find((q) => q.x === x)
  return p && isNumber(p.y) ? p.y : null
}

/** A point's target, or null. A target is a reference value drawn as a ghost line; it is never added to or averaged with the values. */
export const targetAt = (s: ChartSeriesInput, x: string | number): number | null => {
  const t = s.points.find((q) => q.x === x)?.target
  return isNumber(t) ? t : null
}

/** Even x positions: points in the middle of equal bands, so lines and bars share one axis. */
export function xPositions(count: number, box: Box): number[] {
  const w = box.width - box.left - box.right
  return Array.from({ length: count }, (_, i) => box.left + (w * (i + 0.5)) / Math.max(1, count))
}

export interface Segment { points: { x: number; y: number }[] }

/** Runs of consecutive present values. A null ends a run, so the line has a gap there. */
export function segments(values: readonly (number | null)[], xs: readonly number[], y: (v: number) => number): Segment[] {
  const out: Segment[] = []
  let cur: Segment | null = null
  values.forEach((v, i) => {
    if (v === null) { cur = null; return }
    if (!cur) { cur = { points: [] }; out.push(cur) }
    cur.points.push({ x: xs[i], y: y(v) })
  })
  return out
}

const r = (n: number) => Math.round(n * 100) / 100
export const linePath = (s: Segment): string => s.points.map((p, i) => `${i ? 'L' : 'M'}${r(p.x)} ${r(p.y)}`).join(' ')
/** An area closes down to the baseline; a single point has no area. */
export const areaPath = (s: Segment, baseline: number): string =>
  s.points.length < 2 ? '' : `${linePath(s)} L${r(s.points[s.points.length - 1].x)} ${r(baseline)} L${r(s.points[0].x)} ${r(baseline)} Z`

export interface Bar { x: number; y: number; width: number; height: number; value: number; series: number; category: number }

/** Grouped bars: one per series per category, a missing value gets no bar. */
export function groupedBars(series: readonly ChartSeriesInput[], cats: readonly (string | number)[], box: Box, y: YScale): Bar[] {
  const band = (box.width - box.left - box.right) / Math.max(1, cats.length)
  const inner = band * 0.8
  const w = inner / Math.max(1, series.length)
  const zero = y.at(Math.max(0, y.min))
  const bars: Bar[] = []
  cats.forEach((c, ci) => series.forEach((s, si) => {
    const v = valueAt(s, c)
    if (v === null) return
    const top = y.at(v)
    const x = box.left + band * ci + (band - inner) / 2 + w * si
    bars.push({ x: r(x), y: r(Math.min(top, zero)), width: r(Math.max(1, w - 2)), height: r(Math.abs(zero - top)), value: v, series: si, category: ci })
  }))
  return bars
}

/** Stacked bars of non-negative parts. A category with no part present has no bar; a missing part adds nothing and is not drawn. */
export function stackedBars(series: readonly ChartSeriesInput[], cats: readonly (string | number)[], box: Box, y: YScale): Bar[] {
  const band = (box.width - box.left - box.right) / Math.max(1, cats.length)
  const w = band * 0.6
  const bars: Bar[] = []
  cats.forEach((c, ci) => {
    let acc = 0
    series.forEach((s, si) => {
      const v = valueAt(s, c)
      if (v === null || v <= 0) return
      const lo = y.at(acc)
      acc += v
      const hi = y.at(acc)
      bars.push({ x: r(box.left + band * ci + (band - w) / 2), y: r(hi), width: r(w), height: r(lo - hi), value: v, series: si, category: ci })
    })
  })
  return bars
}

/** The stack total scale: stacked charts need a y scale over the sums, not over the parts. */
export function stackedSeriesForScale(series: readonly ChartSeriesInput[], cats: readonly (string | number)[]): ChartSeriesInput[] {
  return [{ id: 'total', name: 'Total', points: cats.map((c) => ({ x: c, y: series.reduce((a, s) => a + Math.max(0, valueAt(s, c) ?? 0), 0) })) }]
}

export interface FunnelStep { label: string; value: number | null; width: number; share: number | null }

/** A funnel from one series: widths relative to the first present step; `share` is each step as a share of the previous present step. */
export function funnelSteps(series: ChartSeriesInput | undefined): FunnelStep[] {
  if (!series) return []
  const first = series.points.find((p) => isNumber(p.y))
  const top = first && isNumber(first.y) ? first.y : 0
  let prev: number | null = null
  return series.points.map((p) => {
    const v = isNumber(p.y) ? p.y : null
    const share = v !== null && prev !== null && prev > 0 ? v / prev : null
    if (v !== null) prev = v
    return { label: p.label ?? String(p.x), value: v, width: v !== null && top > 0 ? Math.max(0.02, Math.min(1, v / top)) : 0, share }
  })
}

/** Which x labels to print so they do not collide: every nth, always including the last. */
export function labelStride(count: number, maxLabels: number): number {
  return Math.max(1, Math.ceil(count / Math.max(1, maxLabels)))
}

/** Average width of one axis-label character in chart units (the tick font is about 12px). */
export const TICK_CHAR_WIDTH = 6.6
/** Fewest characters a printed axis label may be squeezed to before labels are skipped instead. */
export const TICK_MIN_CHARS = 7

/** The axis text for a label: a long label such as "Lease Offered: 290 completed" keeps only what names the category (the value stays in the readout and the table). */
export const tickName = (label: string): string => { const i = label.indexOf(': '); return i > 0 ? label.slice(0, i) : label }

/** Greedy word wrap to at most `maxLines` lines of `chars` characters, ending the last line with an ellipsis when text is cut. */
export function wrapTick(text: string, chars: number, maxLines = 2): string[] {
  const words = text.split(/\s+/).filter(Boolean)
  const lines: string[] = []
  let cur = ''
  let cut = false
  for (const w of words) {
    const next = cur ? `${cur} ${w}` : w
    if (next.length <= chars) { cur = next; continue }
    if (cur) lines.push(cur)
    if (lines.length === maxLines) { cur = ''; cut = true; break }
    cur = w
  }
  if (cur && lines.length < maxLines) lines.push(cur)
  else if (cur) cut = true
  const fit = lines.map((l) => (l.length > chars ? `${l.slice(0, Math.max(1, chars - 1))}…` : l))
  if (cut && fit.length) { const last = fit[fit.length - 1]; if (!last.endsWith('…')) fit[fit.length - 1] = `${last.slice(0, Math.max(1, chars - 1))}…` }
  return fit
}

/** How to print the x-axis labels so they never overlap: every `stride`th label, wrapped to what its slot holds, and whether any needs two lines. */
export function tickLayout(labels: readonly string[], slot: number, maxLabels = 8): { stride: number; lines: string[][]; twoLines: boolean } {
  const names = labels.map(tickName)
  let stride = labelStride(names.length, maxLabels)
  const charsFor = (st: number) => Math.floor((slot * st) / TICK_CHAR_WIDTH)
  const longest = Math.max(0, ...names.map((n) => n.length))
  while (stride < names.length && charsFor(stride) < Math.min(TICK_MIN_CHARS, longest)) stride++
  const chars = Math.max(3, charsFor(stride))
  const lines = names.map((n) => wrapTick(n, chars))
  return { stride, lines, twoLines: lines.some((l, i) => i % stride === 0 && l.length > 1) }
}

export const KIND_NOUN: Record<ChartKind, string> = { LINE: 'line chart', AREA: 'area chart', BAR: 'bar chart', STACKED_BAR: 'stacked bar chart', STACKED_AREA: 'stacked area chart', FUNNEL: 'funnel', HBAR: 'horizontal bar chart', DONUT: 'donut chart', HEATMAP: 'heat map', TREEMAP: 'treemap', SANKEY: 'flow diagram', SCATTER: 'scatter plot', BULLET: 'bullet chart', SLOPE: 'slope chart', MULTIPLES: 'set of small charts', RADAR: 'radar chart', CALENDAR: 'calendar heat map', PARETO: 'Pareto chart', CONTROL: 'chart against an expected band', RANGE: 'spread chart', TIMELINE: 'timeline', GRID: 'grid', STATUS: 'status grid', STACK: 'stack plan', WATERFALL: 'bridge', SKYLINE: 'skyline', BUILDING: 'building view', TERRAIN: 'grid of columns', RIVER: 'view of steps against dates', FLOWMAP: 'flow map', STAIRS: 'set of steps', DAYTHEATRE: 'day view', DIAL: 'dial', GAUGE: 'gauge', SWIMLANES: 'set of lanes', ...MORE_NOUN }

/** A sentence for screen readers: what the chart is, then each series' range and latest value. Missing points are said, not hidden. */
export function textAlternative(kind: ChartKind, title: string, series: readonly ChartSeriesInput[]): string {
  const live = series.filter((s) => s.points.some((p) => isNumber(p.y)))
  if (!live.length) return `${title}. No values to show.`
  const parts = live.map((s) => {
    const pts = s.points.filter((p) => isNumber(p.y))
    const vals = pts.map((p) => p.y as number)
    const last = pts[pts.length - 1]
    const missing = s.points.length - pts.length
    const u = s.unit ?? 'COUNT'
    return `${s.name}: ${pts.length} values from ${formatValue(Math.min(...vals), u)} to ${formatValue(Math.max(...vals), u)}, latest ${formatValue(last.y as number, u)} at ${last.label ?? last.x}${missing ? `, ${missing} missing` : ''}.`
  })
  const noun = KIND_NOUN[kind]
  return `${title}, a ${noun}. ${parts.join(' ')}`
}

export interface DrillTarget { label: string; route: string }

/** The points that can be opened, one per distinct route, first series first. Only in-app paths count (a route that does not start with a single slash is ignored). */
export function drillTargets(series: readonly ChartSeriesInput[]): DrillTarget[] {
  const seen = new Set<string>()
  const out: DrillTarget[] = []
  for (const s of series) for (const p of s.points) {
    if (!p.route || !/^\/(?!\/)/.test(p.route) || seen.has(p.route)) continue
    seen.add(p.route)
    out.push({ label: p.label ?? String(p.x), route: p.route })
  }
  return out
}

const PROPERTY_ROUTE = /^\/(?:performance\/properties|finance\/properties)\/([0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12})$/i

/** The public property id a drill route points at, or null when the route is not a property page. Used to let a chart point filter the page to that property. */
export const propertyIdFromRoute = (route: string): string | null => PROPERTY_ROUTE.exec(route)?.[1]?.toLowerCase() ?? null
