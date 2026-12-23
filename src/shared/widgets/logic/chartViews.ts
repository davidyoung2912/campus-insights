/** Alternative views of one chart's data: which kinds suit it, and the geometry for the kinds that are not on the x/y plot. Pure. */
import { MAX_BLOCKS } from '../../visual/logic/iso'
import { categories, valueAt, type ChartKind, type ChartSeriesInput } from './chart'
import { isNumber } from './format'
import { hasBulletData } from './bullet'
import { isDailyAxis } from './calendar'
import { RADAR_MAX_AXES, RADAR_MAX_SERIES, RADAR_MIN_AXES } from './radar'
import { MULTIPLES_MAX } from './multiples'
import { isForm } from './forms'

/** Starting value, untuned: with fewer items than this a running share says nothing a bar chart does not. */
export const PARETO_MIN = 5

/** Units whose parts add up to a meaningful whole. A percentage or ratio is never stacked or sliced. */
const ADDITIVE = new Set(['COUNT', 'BEDS', 'CURRENCY', 'DAYS', 'HOURS'])
export const isAdditive = (unit: string | undefined): boolean => ADDITIVE.has(unit ?? 'COUNT')

const TIME_X = /^\d{4}(-\d{2})?(-\d{2})?/
export const isTimeAxis = (series: readonly ChartSeriesInput[]): boolean => {
  const xs = categories(series)
  return xs.length > 0 && xs.every((x) => typeof x === 'string' && TIME_X.test(x))
}
const nonNegative = (series: readonly ChartSeriesInput[]): boolean => series.every((s) => s.points.every((p) => !isNumber(p.y) || p.y >= 0))

export const KIND_LABEL: Record<ChartKind, string> = { LINE: 'Line', AREA: 'Area', BAR: 'Columns', STACKED_BAR: 'Stacked columns', STACKED_AREA: 'Stacked area', FUNNEL: 'Funnel', HBAR: 'Bars', DONUT: 'Donut', HEATMAP: 'Heat map', TREEMAP: 'Treemap', SANKEY: 'Flow', SCATTER: 'Scatter', BULLET: 'Against target', SLOPE: 'Slope', MULTIPLES: 'Small charts', RADAR: 'Profile', CALENDAR: 'Calendar', PARETO: 'Pareto', CONTROL: 'Expected band', RANGE: 'Spread', TIMELINE: 'Timeline', GRID: 'Grid', STATUS: 'Status', STACK: 'Stack plan', WATERFALL: 'Bridge', SURVIVAL: 'Survival', BOXPLOT: 'Box plot', HISTOGRAM: 'Histogram', DUMBBELL: 'Dumbbell', DIVERGING: 'Either side', BUMP: 'Rank', TORNADO: 'Tornado', MARIMEKKO: 'Size and mix', BUBBLE: 'Bubbles', PUNCHCARD: 'Punch card', UPTIME: 'Uptime', STRIP: 'Strip', WAFFLE: 'Waffle', HORIZON: 'Horizon', SITEPLAN: 'Site plan', ROOMBOARD: 'Room board', CRITICALPATH: 'Critical path', PROCESSMAP: 'Process map', METRICTREE: 'Metric tree', SCHEDULEBOARD: 'Schedule', SKYLINE: 'Skyline', BUILDING: 'Building', TERRAIN: 'Terrain', RIVER: 'River', FLOWMAP: 'Flow map', STAIRS: 'Stairs', DAYTHEATRE: 'Day view', DIAL: 'Dial', GAUGE: 'Gauge', SWIMLANES: 'Swimlanes' }

/** The kinds that can honestly draw this data, the source kind first. A donut takes at most five parts (the palette has five distinct series colours). A kind is offered only when its reading is true (no stacking of percentages, no donut of a time series). */
export function compatibleKinds(source: ChartKind, series: readonly ChartSeriesInput[]): ChartKind[] {
  const live = series.filter((s) => s.points.some((p) => isNumber(p.y)))
  if (!live.length) return [source]
  const cats = categories(live)
  const unit = live[0].unit
  const additive = live.every((s) => isAdditive(s.unit))
  const many = live.length > 1
  if (source === 'SCATTER') return ['SCATTER']
  // A stack plan or room board is also a building of blocks, offered only while every block can be drawn.
  if ((source === 'STACK' || source === 'ROOMBOARD') && live.reduce((n, s) => n + s.points.length, 0) <= MAX_BLOCKS) return [source, 'BUILDING']
  // These read their points in their own way (bands, ends, states), so no other view is true of them. A Pareto is plain values, so it can also be bars.
  if (isForm(source) && source !== 'PARETO') return [source]
  const out: ChartKind[] = [source]
  const add = (k: ChartKind) => { if (!out.includes(k)) out.push(k) }
  if (isTimeAxis(live) || source === 'LINE' || source === 'AREA') {
    add('LINE'); add('AREA'); add('BAR')
    if (many && additive && nonNegative(live)) { add('STACKED_BAR'); add('STACKED_AREA') }
    if (many && cats.length >= 3) add('HEATMAP')
    if (many && live.length <= MULTIPLES_MAX && cats.length >= 3) add('MULTIPLES')
    if (!many && isDailyAxis(live)) add('CALENDAR')
  } else if (source === 'SANKEY') {
    if (many && additive && nonNegative(live)) add('STACKED_BAR')
    add('HEATMAP')
  } else if (source === 'FUNNEL') {
    add('HBAR'); add('BAR')
  } else {
    add('BAR'); add('HBAR')
    if (!many && isAdditive(unit) && nonNegative(live) && cats.length >= PARETO_MIN) add('PARETO')
    if (many && additive && nonNegative(live)) add('STACKED_BAR')
    if (!many && isAdditive(unit) && nonNegative(live) && cats.length >= 2 && cats.length <= 5) add('DONUT')
    if (!many && isAdditive(unit) && nonNegative(live) && cats.length >= 3 && cats.length <= 40) add('TREEMAP')
    if (many && cats.length >= 3) add('HEATMAP')
    if (!many && hasBulletData(live[0])) add('BULLET')
    const sameUnit = live.every((s) => (s.unit ?? 'COUNT') === (unit ?? 'COUNT'))
    if (live.length === 2 && sameUnit && cats.length >= 2 && cats.length <= 15) add('SLOPE')
    if (many && sameUnit && live.length <= RADAR_MAX_SERIES && cats.length >= RADAR_MIN_AXES && cats.length <= RADAR_MAX_AXES && nonNegative(live)) add('RADAR')
  }
  return out
}

export interface HBarRow { label: string; value: number | null; width: number }
/** Horizontal bars for the first series: widths relative to the largest absolute value; a missing value has no bar. */
export function hbarRows(series: ChartSeriesInput | undefined): HBarRow[] {
  if (!series) return []
  const top = Math.max(0, ...series.points.map((p) => (isNumber(p.y) ? Math.abs(p.y) : 0)))
  return series.points.map((p) => {
    const v = isNumber(p.y) ? p.y : null
    return { label: p.label ?? String(p.x), value: v, width: v !== null && top > 0 ? Math.max(0.01, Math.abs(v) / top) : 0 }
  })
}

export interface Slice { label: string; value: number; share: number; path: string; index: number }
const pt = (cx: number, cy: number, r: number, a: number) => `${Math.round((cx + r * Math.sin(a)) * 100) / 100} ${Math.round((cy - r * Math.cos(a)) * 100) / 100}`

/** Donut slices (clockwise from the top) for the present, positive values of one series. A missing or zero value has no slice. */
export function donutSlices(series: ChartSeriesInput | undefined, cx: number, cy: number, outer: number, inner: number): Slice[] {
  if (!series) return []
  const parts = series.points.flatMap((p, index) => (isNumber(p.y) && p.y > 0 ? [{ label: p.label ?? String(p.x), value: p.y, index }] : []))
  const total = parts.reduce((a, p) => a + p.value, 0)
  if (total <= 0) return []
  let a0 = 0
  return parts.map((p) => {
    const share = p.value / total
    const a1 = a0 + Math.min(share, 0.9999) * Math.PI * 2
    const big = a1 - a0 > Math.PI ? 1 : 0
    const path = `M${pt(cx, cy, outer, a0)} A${outer} ${outer} 0 ${big} 1 ${pt(cx, cy, outer, a1)} L${pt(cx, cy, inner, a1)} A${inner} ${inner} 0 ${big} 0 ${pt(cx, cy, inner, a0)} Z`
    a0 += share * Math.PI * 2
    return { ...p, share, path }
  })
}

export interface HeatCell { value: number | null; level: number }
export interface HeatGrid { cols: (string | number)[]; rows: { id: string; name: string; unit: string; cells: HeatCell[] }[] }
/** A grid of series (rows) by category (columns). The level (0 to 1) is each row's own scale, so a small series is not washed out by a large one; a missing value is a gap. */
export function heatGrid(series: readonly ChartSeriesInput[]): HeatGrid {
  const cols = categories(series)
  return {
    cols,
    rows: series.map((s) => {
      const vals = cols.map((c) => valueAt(s, c))
      const nums = vals.filter(isNumber)
      const lo = nums.length ? Math.min(...nums) : 0
      const hi = nums.length ? Math.max(...nums) : 0
      return { id: s.id, name: s.name, unit: s.unit ?? 'COUNT', cells: vals.map((v) => ({ value: v, level: v === null ? 0 : hi === lo ? 0.5 : (v - lo) / (hi - lo) })) }
    }),
  }
}

/** Running totals for a stacked area. A category where a part is missing breaks the stack from that part up (a gap, never a zero). */
export function cumulativeSeries(series: readonly ChartSeriesInput[], cats: readonly (string | number)[]): ChartSeriesInput[] {
  const acc = cats.map(() => 0)
  const broken = cats.map(() => false)
  return series.map((s) => ({
    ...s,
    points: cats.map((c, i) => {
      const v = valueAt(s, c)
      if (v === null) broken[i] = true
      else acc[i] += v
      return { x: c, y: broken[i] ? null : acc[i] }
    }),
  }))
}

export const ZOOM_STEPS = [12, 6] as const

/** Zoom choices for a time axis: only those shorter than the data, so a short series offers none. */
export function zoomChoices(series: readonly ChartSeriesInput[]): number[] {
  if (!isTimeAxis(series)) return []
  const n = categories(series).length
  return ZOOM_STEPS.filter((z) => z < n)
}

/** The last `count` points of the shared axis (null keeps everything); every series is cut at the same place, so they still line up. */
export function zoomSeries(series: readonly ChartSeriesInput[], count: number | null): ChartSeriesInput[] {
  if (count === null) return [...series]
  const keep = new Set(categories(series).slice(-count))
  return series.map((s) => ({ ...s, points: s.points.filter((p) => keep.has(p.x)) }))
}

export interface ZoomRange { from: number; to: number }

/** The categories from index `from` to `to` (inclusive) of the shared axis; every series is cut at the same place. A range outside the axis is clamped. */
export function zoomRange(series: readonly ChartSeriesInput[], range: ZoomRange | null): ChartSeriesInput[] {
  if (!range) return [...series]
  const cats = categories(series)
  const keep = new Set(cats.slice(Math.max(0, range.from), Math.min(cats.length - 1, range.to) + 1))
  return series.map((s) => ({ ...s, points: s.points.filter((p) => keep.has(p.x)) }))
}

/** Whether a dragged span of the current view is wide enough to zoom to (at least three points), and where it lands on the full axis. */
export function brushRange(view: ZoomRange | null, a: number, b: number, fullLength: number): ZoomRange | null {
  const lo = Math.min(a, b), hi = Math.max(a, b)
  if (hi - lo < 2) return null
  const base = view?.from ?? 0
  const next = { from: base + lo, to: Math.min(fullLength - 1, base + hi) }
  return next.to - next.from >= 2 ? next : null
}
