/**
 * Per-column filters, rows shown and the whole remembered view of a table (docs/chart-filters-plan.md, F3). Pure.
 * Like the chart filters these only cut or reorder rows the table already holds; they never make a figure. Stored data is untrusted, so reading goes through `sanitiseView`.
 */
import type { ColumnInput, Row, Sort } from './table'
import { cellText } from './table'
import { MAX_SORTS, parseLayout, type TableLayout } from './tableLayout'

export type ColumnFilter =
  | { kind: 'values'; values: string[] }
  | { kind: 'range'; min?: number; max?: number }
  | { kind: 'dates'; from?: string; to?: string }

export type ColumnFilters = Readonly<Record<string, ColumnFilter>>

/** Starting values, untuned: a pick-list is offered only for 2 to this many distinct values; the choices for rows shown. */
export const VALUES_MAX = 30
export const ROW_CHOICES: readonly number[] = [10, 25]

/** A view the person named ("My late items"): columns, sorts, filters and rows shown. Display state only; nothing in it is data. */
export interface NamedView extends TableLayout { name: string; sorts: Sort[]; filters: ColumnFilters; rows: number | null }
/** Starting values, untuned: named views per table, and the longest name. Five small views per table keep the 60-table, 16 KB preference budget safe. */
export const MAX_NAMED = 5
export const NAME_MAX = 30

export interface TableView extends TableLayout { sorts: Sort[]; filters: ColumnFilters; rows: number | null; keep: boolean; named: NamedView[]; opening: string | null }
export const DEFAULT_VIEW: TableView = { order: [], hidden: [], sorts: [], filters: {}, rows: null, keep: false, named: [], opening: null }

const PLAIN = ['NUMBER', 'COUNT', 'BEDS', 'DAYS', 'HOURS', 'SCORE', 'CURRENCY', 'PERCENT', 'RATIO']
const DATE = /^\d{4}-\d{2}-\d{2}/

/** What kind of filter suits a column: a link has none. */
export function filterKind(col: ColumnInput): ColumnFilter['kind'] | null {
  if (col.dataType === 'LINK') return null
  if (col.dataType === 'DATE') return 'dates'
  if (PLAIN.includes(col.dataType)) return 'range'
  return 'values'
}

const present = (v: unknown) => v !== null && v !== undefined && v !== ''

/** The distinct shown texts of a text column, sorted; empty when a pick-list would not help (one value, or too many). */
export function distinctValues(rows: readonly Row[], col: ColumnInput): string[] {
  const seen = new Set<string>()
  for (const r of rows) if (present(r[col.key])) seen.add(cellText(col, r))
  return seen.size >= 2 && seen.size <= VALUES_MAX ? [...seen].sort((a, b) => a.localeCompare(b)) : []
}

/** Whether a column can be filtered for these rows (a pick-list needs a short list of values). */
export function canFilter(rows: readonly Row[], col: ColumnInput): boolean {
  const kind = filterKind(col)
  return kind === 'values' ? distinctValues(rows, col).length > 0 : kind !== null
}

export function isActive(f: ColumnFilter | undefined): boolean {
  if (!f) return false
  if (f.kind === 'values') return f.values.length > 0
  if (f.kind === 'range') return f.min !== undefined || f.max !== undefined
  return !!f.from || !!f.to
}

/** Rows that pass every active filter. A row with no value in a filtered column does not pass. */
export function applyColumnFilters(rows: readonly Row[], cols: readonly ColumnInput[], filters: ColumnFilters): Row[] {
  const active = cols.filter((c) => isActive(filters[c.key]))
  if (!active.length) return [...rows]
  return rows.filter((r) => active.every((c) => {
    const f = filters[c.key]
    const v = r[c.key]
    if (!present(v)) return false
    if (f.kind === 'values') return f.values.includes(cellText(c, r))
    if (f.kind === 'range') return typeof v === 'number' && Number.isFinite(v) && (f.min === undefined || v >= f.min) && (f.max === undefined || v <= f.max)
    const d = String(v).slice(0, 10)
    return DATE.test(d) && (!f.from || d >= f.from) && (!f.to || d <= f.to)
  }))
}

/** A column's filter set, replaced or (when empty) removed. */
export function withColumnFilter(filters: ColumnFilters, key: string, next: ColumnFilter | null): ColumnFilters {
  const { [key]: _old, ...rest } = filters
  return next && isActive(next) ? { ...rest, [key]: next } : rest
}

/** Rows to draw: all, or the first `limit`. Returns how many are hidden so the table can say so. */
export function limitRows<T>(rows: readonly T[], limit: number | null): { shown: T[]; hidden: number } {
  if (limit === null || rows.length <= limit) return { shown: [...rows], hidden: 0 }
  return { shown: rows.slice(0, limit), hidden: rows.length - limit }
}

/** A sentence for the active filters, e.g. "Status is Open or Late; Cost from 500". */
export function describeColumnFilters(filters: ColumnFilters, cols: readonly ColumnInput[]): string {
  const parts: string[] = []
  for (const c of cols) {
    const f = filters[c.key]
    if (!isActive(f)) continue
    if (f.kind === 'values') parts.push(`${c.label} is ${f.values.join(' or ')}`)
    else if (f.kind === 'range') parts.push(`${c.label} ${f.min !== undefined && f.max !== undefined ? `from ${f.min} to ${f.max}` : f.min !== undefined ? `from ${f.min}` : `up to ${f.max}`}`)
    else parts.push(`${c.label} ${f.from && f.to ? `from ${f.from} to ${f.to}` : f.from ? `from ${f.from}` : `up to ${f.to}`}`)
  }
  return parts.join('; ')
}

const num = (v: unknown): number | undefined => (typeof v === 'number' && Number.isFinite(v) ? v : undefined)
const day = (v: unknown): string | undefined => (typeof v === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(v) ? v : undefined)

/** A name as stored: control characters out, spaces collapsed, at most NAME_MAX characters. Empty when nothing is left. */
export const cleanViewName = (s: unknown): string => (typeof s === 'string' ? [...s].map((ch) => (ch.charCodeAt(0) < 32 || ch.charCodeAt(0) === 127 ? ' ' : ch)).join('').replace(/\s+/g, ' ').trim().slice(0, NAME_MAX).trim() : '')

type Choices = { sorts: Sort[]; filters: ColumnFilters; rows: number | null }

/** The sorts, filters and rows of a stored object that still apply to these columns. */
function readChoices(o: Record<string, unknown>, cols: readonly ColumnInput[]): Choices {
  const keys = new Set(cols.map((c) => c.key))
  const sorts: Sort[] = []
  if (Array.isArray(o.sorts)) {
    for (const s of o.sorts) {
      const k = (s as { key?: unknown })?.key
      const d = (s as { dir?: unknown })?.dir
      if (typeof k === 'string' && keys.has(k) && (d === 'asc' || d === 'desc') && !sorts.some((x) => x.key === k) && sorts.length < MAX_SORTS) sorts.push({ key: k, dir: d })
    }
  }
  let filters: ColumnFilters = {}
  if (o.filters && typeof o.filters === 'object') {
    for (const c of cols) {
      const f = (o.filters as Record<string, unknown>)[c.key] as Record<string, unknown> | undefined
      const kind = filterKind(c)
      if (!f || typeof f !== 'object' || f.kind !== kind) continue
      if (kind === 'values' && Array.isArray(f.values)) filters = withColumnFilter(filters, c.key, { kind, values: f.values.filter((x): x is string => typeof x === 'string').slice(0, VALUES_MAX) })
      else if (kind === 'range') filters = withColumnFilter(filters, c.key, { kind, min: num(f.min), max: num(f.max) })
      else if (kind === 'dates') filters = withColumnFilter(filters, c.key, { kind, from: day(f.from), to: day(f.to) })
    }
  }
  const rows = typeof o.rows === 'number' && ROW_CHOICES.includes(o.rows) ? o.rows : null
  return { sorts, filters, rows }
}

/** The sorts, filters and rows that still apply to these columns, for a change Winston proposes (the same reading a stored view goes through). */
export const sanitiseChoices = readChoices

/** Named views from stored data: at most MAX_NAMED, each with a clean, unique name and choices that still apply. */
function readNamed(raw: unknown, cols: readonly ColumnInput[]): NamedView[] {
  if (!Array.isArray(raw)) return []
  const out: NamedView[] = []
  for (const item of raw) {
    if (!item || typeof item !== 'object' || out.length >= MAX_NAMED) continue
    const o = item as Record<string, unknown>
    const name = cleanViewName(o.name)
    if (!name || out.some((n) => n.name.toLowerCase() === name.toLowerCase())) continue
    const layout = parseLayout(o)
    out.push({ name, order: layout.order, hidden: layout.hidden, ...readChoices(o, cols) })
  }
  return out
}

/**
 * A view from stored data against the table's columns: unknown columns, wrong kinds and bad values drop; nothing malformed survives.
 * The opening view (when the person marked one) fills in the sorts, filters and rows of a table whose own view is not kept.
 */
export function sanitiseView(raw: unknown, cols: readonly ColumnInput[]): TableView {
  if (!raw || typeof raw !== 'object') return DEFAULT_VIEW
  const o = raw as Record<string, unknown>
  const layout = parseLayout(o)
  const keep = o.keep === true
  const named = readNamed(o.named, cols)
  const openName = cleanViewName(o.opening)
  const open = named.find((n) => n.name.toLowerCase() === openName.toLowerCase())
  const own = keep ? readChoices(o, cols) : { sorts: [], filters: {}, rows: null }
  if (!keep && open) {
    const empty = layout.order.length === 0 && layout.hidden.length === 0
    return { order: empty ? open.order : layout.order, hidden: empty ? open.hidden : layout.hidden, sorts: open.sorts, filters: open.filters, rows: open.rows, keep, named, opening: open.name }
  }
  return { order: layout.order, hidden: layout.hidden, ...own, keep, named, opening: open?.name ?? null }
}

/** What is saved: the layout always; sorts, filters and rows only when the person asked to keep this view. */
export function storedView(v: TableView): Record<string, unknown> | null {
  const layout = v.order.length || v.hidden.length ? { order: [...v.order], hidden: [...v.hidden] } : null
  const out: Record<string, unknown> = { ...(layout ?? {}) }
  if (v.keep) Object.assign(out, { keep: true, sorts: v.sorts, filters: v.filters, rows: v.rows })
  if (v.named.length > 0) {
    out.named = v.named
    if (v.opening) out.opening = v.opening
  }
  return Object.keys(out).length ? out : null
}

/**
 * The `view` query for "Export this view": visible columns in order, sorts, active filters (without the client's `kind` tag) and rows shown. Null when nothing differs from the dashboard's own table.
 * A text search is not part of it (the server cannot match the shown text of formatted cells), so the caller says so.
 */
export function exportViewJson(v: TableView, visibleKeys: readonly string[], allKeys: readonly string[]): string | null {
  const out: Record<string, unknown> = {}
  if (visibleKeys.length && (visibleKeys.length !== allKeys.length || visibleKeys.some((k, i) => k !== allKeys[i]))) out.columns = visibleKeys
  if (v.sorts.length) out.sorts = v.sorts
  const filters: Record<string, unknown> = {}
  for (const [k, f] of Object.entries(v.filters)) {
    if (!isActive(f)) continue
    const { kind: _kind, ...rest } = f
    filters[k] = rest
  }
  if (Object.keys(filters).length) out.filters = filters
  if (v.rows !== null) out.rows = v.rows
  return Object.keys(out).length ? JSON.stringify(out) : null
}

export const hasViewChoices = (v: TableView): boolean => v.sorts.length > 0 || Object.values(v.filters).some(isActive) || v.rows !== null
export const isDefaultTableView = (v: TableView): boolean => v.order.length === 0 && v.hidden.length === 0 && !hasViewChoices(v)
