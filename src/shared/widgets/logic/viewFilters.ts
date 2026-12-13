/**
 * View filters for charts: which controls are honest for a data shape, and the pure transform that applies them. Framework-free (docs/chart-filters-plan.md).
 * These only reorder, cut or regroup values the chart already holds; they never calculate a figure. A person's saved choice is untrusted input, so `sanitise` drops anything that does not apply.
 */
import { categories, valueAt, type ChartKind, type ChartPointInput, type ChartSeriesInput } from './chart'
import { isNumber } from './format'
import { isAdditive, isTimeAxis, zoomChoices } from './chartViews'

export type OrderChoice = 'desc' | 'asc' | 'label'

export interface ViewFilters {
  /** Order of the categories. Never on a time axis (chronological). */
  order?: OrderChoice
  /** Keep this many categories (after ordering). */
  top?: number
  /** With `top`: add the remaining categories up as one "Other" (additive units only). */
  rest?: boolean
  /** Drop categories where every series is missing or zero. */
  hideEmpty?: boolean
  /** Time axis: only the last n points. Kept as a count so a saved choice keeps rolling forward. */
  last?: number
  /** Series ids hidden in the legend. */
  hidden?: string[]
  /** The chosen view kind. */
  view?: ChartKind
}

export interface FilterCapabilities {
  orders: OrderChoice[]
  top: number[]
  rest: boolean
  hideEmpty: boolean
  last: number[]
  series: boolean
}

/** Starting values, untuned. */
export const TOP_CHOICES = [5, 10] as const
/** A category chart with fewer categories than this offers no Top N: cutting a short list says nothing. */
export const TOP_MIN_CATEGORIES = 7
export const MAX_HIDDEN = 12
export const OTHER_ID = 'Other'

/** Sources that draw one value per category and read honestly in any order. A funnel is ordered by its stages and the forms read their points their own way. */
const CATEGORY_SOURCES: readonly ChartKind[] = ['BAR', 'HBAR', 'DONUT', 'TREEMAP', 'STACKED_BAR', 'HEATMAP', 'PARETO']
const TIME_SOURCES: readonly ChartKind[] = ['LINE', 'AREA', 'BAR', 'STACKED_BAR', 'STACKED_AREA']

export const NO_CAPABILITIES: FilterCapabilities = { orders: [], top: [], rest: false, hideEmpty: false, last: [], series: false }

const nonNegative = (series: readonly ChartSeriesInput[]) => series.every((s) => s.points.every((p) => !isNumber(p.y) || p.y >= 0))
const liveSeries = (series: readonly ChartSeriesInput[]) => series.filter((s) => s.points.some((p) => isNumber(p.y)))
const labelOf = (p: ChartPointInput) => p.label ?? String(p.x)

/** What can be offered for this chart as the screen or server drew it (before any filter). */
export function filterCapabilities(source: ChartKind, series: readonly ChartSeriesInput[]): FilterCapabilities {
  const live = liveSeries(series)
  if (!live.length) return NO_CAPABILITIES
  const many = live.length > 1
  const additive = live.every((s) => isAdditive(s.unit))
  const hideSeries = many
  if (isTimeAxis(live)) {
    return { ...NO_CAPABILITIES, last: TIME_SOURCES.includes(source) ? zoomChoices(live) : [], series: hideSeries && TIME_SOURCES.includes(source) }
  }
  if (!CATEGORY_SOURCES.includes(source)) return NO_CAPABILITIES
  const cats = categories(live)
  // Many series have no single value to rank by unless their parts add up.
  const rankable = !many || additive
  const orders: OrderChoice[] = source === 'PARETO' ? [] : [...(rankable ? (['desc', 'asc'] as const) : []), 'label']
  const top = rankable && source !== 'PARETO' && cats.length >= TOP_MIN_CATEGORIES ? TOP_CHOICES.filter((n) => n < cats.length) : []
  const empties = cats.some((c) => live.every((s) => (valueAt(s, c) ?? 0) === 0))
  return { orders, top: [...top], rest: top.length > 0 && additive && nonNegative(live), hideEmpty: empties, last: [], series: hideSeries && source !== 'DONUT' && source !== 'TREEMAP' }
}

export interface FilteredView { series: ChartSeriesInput[]; notes: string[] }

const rank = (live: readonly ChartSeriesInput[], c: string | number): number | null => {
  const vals = live.map((s) => valueAt(s, c)).filter(isNumber)
  return vals.length ? vals.reduce((a, b) => a + b, 0) : null
}

/** Applies the filters the capabilities allow (the rest are ignored). The notes say in words what was done, for the written summary. */
export function applyFilters(series: readonly ChartSeriesInput[], filters: ViewFilters, caps: FilterCapabilities): FilteredView {
  const notes: string[] = []
  if (caps.last.length && filters.last && filters.last < categories(series).length) {
    const keep = new Set(categories(series).slice(-filters.last))
    notes.push(`Showing the last ${filters.last} periods.`)
    return { series: series.map((s) => ({ ...s, points: s.points.filter((p) => keep.has(p.x)) })), notes }
  }
  if (!caps.orders.length && !caps.top.length && !caps.hideEmpty) return { series: [...series], notes }
  let cats = categories(series)
  const total = cats.length
  if (caps.hideEmpty && filters.hideEmpty) {
    const kept = cats.filter((c) => series.some((s) => (valueAt(s, c) ?? 0) !== 0))
    if (kept.length < cats.length) notes.push(`${cats.length - kept.length} empty categories are hidden.`)
    cats = kept
  }
  const top = caps.top.includes(filters.top ?? -1) ? filters.top! : undefined
  const wanted = filters.order && caps.orders.includes(filters.order) ? filters.order : undefined
  // A cut-off needs a ranking: without a chosen one it takes the largest.
  const order: OrderChoice | undefined = wanted ?? (top ? (caps.orders.includes('desc') ? 'desc' : undefined) : undefined)
  const live = liveSeries(series)
  if (order === 'label') {
    const text = new Map(series.flatMap((s) => s.points).map((p) => [p.x, labelOf(p)]))
    cats = [...cats].sort((a, b) => (text.get(a) ?? String(a)).localeCompare(text.get(b) ?? String(b), undefined, { numeric: true }))
    notes.push('Ordered A to Z.')
  } else if (order) {
    const sign = order === 'desc' ? -1 : 1
    const keyed = cats.map((c, i) => ({ c, i, v: rank(live, c) }))
    keyed.sort((a, b) => (a.v === null || b.v === null ? (a.v === b.v ? a.i - b.i : a.v === null ? 1 : -1) : (a.v - b.v) * sign || a.i - b.i))
    cats = keyed.map((k) => k.c)
    if (!top) notes.push(order === 'desc' ? 'Largest first.' : 'Smallest first.')
  }
  let dropped: (string | number)[] = []
  if (top && cats.length > top) {
    dropped = cats.slice(top)
    cats = cats.slice(0, top)
    notes.push(`Showing the ${order === 'asc' ? 'smallest' : 'largest'} ${top} of ${total}.`)
  }
  const pos = new Map(cats.map((c, i) => [c, i]))
  const out = series.map((s) => {
    const points: ChartPointInput[] = s.points.filter((p) => pos.has(p.x)).sort((a, b) => pos.get(a.x)! - pos.get(b.x)!)
    if (filters.rest && caps.rest && dropped.length) {
      const vals = dropped.map((c) => valueAt(s, c)).filter(isNumber)
      points.push({ x: OTHER_ID, label: `Other (${dropped.length} items)`, y: vals.length ? vals.reduce((a, b) => a + b, 0) : null })
    }
    return { ...s, points }
  })
  if (filters.rest && caps.rest && dropped.length) notes.push(`The other ${dropped.length} are added up as Other.`)
  return { series: out, notes }
}

const isOrder = (v: unknown): v is OrderChoice => v === 'desc' || v === 'asc' || v === 'label'

/** A filter set from stored data. Unknown, malformed or inapplicable fields are dropped; the result holds only non-default fields. */
export function sanitise(raw: unknown, caps: FilterCapabilities, known: { seriesIds: readonly string[]; views: readonly ChartKind[] }): ViewFilters {
  if (!raw || typeof raw !== 'object' || Array.isArray(raw)) return {}
  const o = raw as Record<string, unknown>
  const out: ViewFilters = {}
  if (isOrder(o.order) && caps.orders.includes(o.order)) out.order = o.order
  if (typeof o.top === 'number' && caps.top.includes(o.top)) out.top = o.top
  if (out.top && o.rest === true && caps.rest) out.rest = true
  if (o.hideEmpty === true && caps.hideEmpty) out.hideEmpty = true
  if (typeof o.last === 'number' && caps.last.includes(o.last)) out.last = o.last
  if (Array.isArray(o.hidden) && caps.series) {
    const ids = [...new Set(o.hidden.filter((x): x is string => typeof x === 'string' && known.seriesIds.includes(x)))].slice(0, MAX_HIDDEN)
    if (ids.length && ids.length < known.seriesIds.length) out.hidden = ids
  }
  if (typeof o.view === 'string' && (known.views as readonly string[]).includes(o.view)) out.view = o.view as ChartKind
  return out
}

export const isDefaultFilters = (f: ViewFilters): boolean => Object.keys(f).length === 0

/** Whether anything but the view kind or hidden series (the two a legend and view chips already show) is set. */
export const hasDataFilters = (f: ViewFilters): boolean => !!(f.order || f.top || f.rest || f.hideEmpty || f.last)

const ORDER_WORDS: Record<OrderChoice, string> = { desc: 'Largest first', asc: 'Smallest first', label: 'A to Z' }

/** The active choices in words, for the filter bar ("Largest first · Top 5 · Other"). Empty at default. */
export function describeFilters(f: ViewFilters): string {
  const parts: string[] = []
  if (f.order) parts.push(ORDER_WORDS[f.order])
  if (f.top) parts.push(`Top ${f.top}`)
  if (f.rest) parts.push('Rest as Other')
  if (f.hideEmpty) parts.push('Empty hidden')
  if (f.last) parts.push(`Last ${f.last}`)
  if (f.hidden?.length) parts.push(`${f.hidden.length} hidden`)
  return parts.join(' · ')
}

export const ORDER_LABEL = ORDER_WORDS
