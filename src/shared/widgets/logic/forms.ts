/**
 * The chart forms that are not an x/y plot of values: Pareto, expected band, spread, timeline, shared-scale grid, status grid and stack plan. Pure geometry, plus the sentence and
 * the table that say the same thing without the picture. A missing value stays missing.
 */
import { categories, type ChartKind, type ChartPointInput, type ChartSeriesInput } from './chart'
import { formatValue, isNumber, NOT_AVAILABLE } from './format'

export type FormKind = 'PARETO' | 'CONTROL' | 'RANGE' | 'TIMELINE' | 'GRID' | 'STATUS' | 'STACK' | 'WATERFALL'
export const FORM_KINDS: readonly ChartKind[] = ['PARETO', 'CONTROL', 'RANGE', 'TIMELINE', 'GRID', 'STATUS', 'STACK', 'WATERFALL']
export const isForm = (kind: ChartKind): kind is FormKind => FORM_KINDS.includes(kind)

const name = (p: ChartPointInput): string => p.label ?? String(p.x)
const text = (v: number | null | undefined, unit: string): string => (isNumber(v) ? formatValue(v, unit) : NOT_AVAILABLE)

export interface ParetoRow { label: string; value: number; width: number; share: number; running: number }
/** Largest first, with each row's share and the running share. Rows without a positive value are left out: they add nothing to the total. */
export function paretoRows(series: ChartSeriesInput | undefined): ParetoRow[] {
  const parts = (series?.points ?? []).flatMap((p) => (isNumber(p.y) && p.y > 0 ? [{ label: name(p), value: p.y }] : [])).toSorted((a, b) => b.value - a.value)
  const total = parts.reduce((a, p) => a + p.value, 0)
  let sum = 0
  return parts.map((p) => {
    sum += p.value
    return { ...p, width: p.value / parts[0]!.value, share: p.value / total, running: sum / total }
  })
}

/** Where `v` sits between `lo` and `hi`, from 0 to 1. */
const place = (v: number, lo: number, hi: number): number => (hi === lo ? 0.5 : (v - lo) / (hi - lo))
function extent(values: readonly (number | null | undefined)[]): [number, number] {
  const nums = values.filter(isNumber)
  return nums.length ? [Math.min(...nums), Math.max(...nums)] : [0, 1]
}

export interface RangeRow { label: string; low: number; mid: number | null; high: number; lowAt: number; midAt: number | null; highAt: number }
/** Lowest, middle and highest for each row, on one scale. A row without both ends is left out. */
export function rangeRows(series: ChartSeriesInput | undefined): RangeRow[] {
  const points = (series?.points ?? []).filter((p) => isNumber(p.low) && isNumber(p.high))
  const [lo, hi] = extent(points.flatMap((p) => [p.low, p.high, p.y]))
  return points.map((p) => {
    const low = p.low as number, high = p.high as number, mid = isNumber(p.y) ? p.y : null
    return { label: name(p), low, mid, high, lowAt: place(low, lo, hi), midAt: mid === null ? null : place(mid, lo, hi), highAt: place(high, lo, hi) }
  })
}

const DAY = 86_400_000
/** A timeline's ends are whole days since 1 January 1970. */
export const dayText = (day: number): string => new Date(day * DAY).toISOString().slice(0, 10)

export interface TimelineRow { label: string; from: number; to: number; left: number; width: number }
export interface Timeline { rows: TimelineRow[]; first: number; last: number }
export function timeline(series: ChartSeriesInput | undefined): Timeline {
  const points = (series?.points ?? []).filter((p) => isNumber(p.low) && isNumber(p.high))
  const [first, last] = extent(points.flatMap((p) => [p.low, p.high]))
  return {
    first,
    last,
    rows: points.map((p) => {
      const from = p.low as number, to = Math.max(p.high as number, from)
      return { label: name(p), from, to, left: place(from, first, last), width: Math.max(0.015, place(to, first, last) - place(from, first, last)) }
    }),
  }
}

export interface Step { label: string; value: number | null; left: number; width: number; down: boolean }
/** A bridge: each bar runs from the server's `low` to its `high` on one scale, and `y` is the signed change (or the total). Nothing is added up here. */
export function steps(series: ChartSeriesInput | undefined): Step[] {
  const points = (series?.points ?? []).filter((p) => isNumber(p.low) && isNumber(p.high))
  const [lo, hi] = extent(points.flatMap((p) => [p.low, p.high]))
  const floor = Math.min(lo, 0), ceil = Math.max(hi, 0)
  return points.map((p) => ({ label: name(p), value: isNumber(p.y) ? p.y : null, left: place(p.low as number, floor, ceil), width: Math.max(0.01, place(p.high as number, floor, ceil) - place(p.low as number, floor, ceil)), down: isNumber(p.y) && p.y < 0 }))
}

export interface Grid { cols: string[]; rows: { id: string; name: string; unit: string; cells: { value: number | null; level: number; note?: string }[] }[] }
/** Series by category on one shared scale, so any two cells can be compared (unlike the heat map, which grades each row on its own). */
export function grid(series: readonly ChartSeriesInput[]): Grid {
  const cols = categories(series)
  const [lo, hi] = extent(series.flatMap((s) => s.points.map((p) => p.y)))
  return {
    cols: cols.map(String),
    rows: series.map((s) => ({
      id: s.id,
      name: s.name,
      unit: s.unit ?? 'COUNT',
      cells: cols.map((c) => {
        const p = s.points.find((x) => x.x === c)
        const value = p && isNumber(p.y) ? p.y : null
        return { value, level: value === null ? 0 : place(value, lo, hi), note: p?.label }
      }),
    })),
  }
}

/** A status cell's value is a state, not a measure. Each state has its own mark, so colour is never the only cue. */
export const STATES = [{ key: 'bad', mark: '✕', word: 'Problem' }, { key: 'watch', mark: '!', word: 'Watch' }, { key: 'good', mark: '✓', word: 'Good' }, { key: 'none', mark: '·', word: 'Not applicable' }] as const
export const stateOf = (v: number | null | undefined) => STATES[isNumber(v) && v >= 0 && v < STATES.length ? Math.trunc(v) : 3]!

export interface ControlPoint { label: string; value: number | null; low: number | null; high: number | null; outside: boolean }
export function controlPoints(series: ChartSeriesInput | undefined): ControlPoint[] {
  return (series?.points ?? []).map((p) => {
    const value = isNumber(p.y) ? p.y : null, low = isNumber(p.low) ? p.low : null, high = isNumber(p.high) ? p.high : null
    return { label: name(p), value, low, high, outside: value !== null && ((low !== null && value < low) || (high !== null && value > high)) }
  })
}

export interface FormTable { head: string[]; rows: string[][] }
export function formTable(kind: FormKind, series: readonly ChartSeriesInput[]): FormTable {
  const first = series[0]
  const unit = first?.unit ?? 'COUNT'
  if (kind === 'PARETO') return { head: ['Item', first?.name ?? 'Value', 'Share', 'Running share'], rows: paretoRows(first).map((r) => [r.label, text(r.value, unit), text(r.share, 'PERCENT'), text(r.running, 'PERCENT')]) }
  if (kind === 'RANGE') return { head: ['Item', 'Lowest', 'Middle', 'Highest'], rows: rangeRows(first).map((r) => [r.label, text(r.low, unit), text(r.mid, unit), text(r.high, unit)]) }
  if (kind === 'TIMELINE') return { head: ['Item', 'From', 'To'], rows: timeline(first).rows.map((r) => [r.label, dayText(r.from), dayText(r.to)]) }
  if (kind === 'CONTROL') return { head: ['Period', first?.name ?? 'Value', 'Expected from', 'Expected to'], rows: controlPoints(first).map((p) => [p.label, text(p.value, unit), text(p.low, unit), text(p.high, unit)]) }
  if (kind === 'STACK') return { head: ['Row', 'Item', 'State'], rows: series.flatMap((s) => s.points.map((p) => [s.name, name(p), stateOf(p.y).word])) }
  if (kind === 'WATERFALL') return { head: ['Step', first?.name ?? 'Value'], rows: steps(first).map((r) => [r.label, text(r.value, unit)]) }
  const g = grid(series)
  return {
    head: ['', ...g.cols],
    rows: g.rows.map((r) => [r.name, ...r.cells.map((c) => (kind === 'STATUS' ? c.note ?? stateOf(c.value).word : c.value === null ? NOT_AVAILABLE : formatValue(c.value, r.unit)))]),
  }
}

const NOUN: Record<FormKind, string> = {
  PARETO: 'Pareto chart', CONTROL: 'chart against an expected band', RANGE: 'spread chart', TIMELINE: 'timeline', GRID: 'grid', STATUS: 'status grid', STACK: 'stack plan', WATERFALL: 'bridge from one total to another',
}

/** The sentence for screen readers: what the picture is and what stands out. The table beneath holds every figure. */
export function formSummary(kind: FormKind, title: string, series: readonly ChartSeriesInput[]): string {
  const lead = `${title}, a ${NOUN[kind]}.`
  const table = formTable(kind, series)
  if (!table.rows.length) return `${title}. No values to show.`
  if (kind === 'PARETO') {
    const rows = paretoRows(series[0])
    const most = rows.findIndex((r) => r.running >= 0.8) + 1
    return `${lead} ${rows.length} items; the largest is ${rows[0]!.label}, and the largest ${most} make up at least 80% of the total.`
  }
  if (kind === 'CONTROL') {
    const out = controlPoints(series[0]).filter((p) => p.outside)
    return `${lead} ${out.length === 0 ? 'No period is outside the expected band.' : `${out.length} periods are outside the expected band, the latest ${out.at(-1)!.label}.`}`
  }
  if (kind === 'STATUS' || kind === 'STACK') {
    const states = series.flatMap((s) => s.points.map((p) => stateOf(p.y).key))
    return `${lead} ${states.length} cells: ${states.filter((s) => s === 'bad').length} with a problem and ${states.filter((s) => s === 'watch').length} to watch.`
  }
  return `${lead} ${table.rows.length} rows. The table below lists them.`
}
