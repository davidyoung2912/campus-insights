import type { TableEntry, TableHandle } from '../widgets/logic/tableBridge'
import { applyColumnFilters, isActive } from '../widgets/logic/tableFilters'
import { MAX_SORTS } from '../widgets/logic/tableLayout'

/**
 * How the table in view is arranged, sent with a question so Winston can say which rows the person means (docs/winston-context-plan.md, W3). Display state only: column keys and shown labels,
 * the filters that are on, and how many rows pass them. No cell value is sent except the words of a pick-list filter the person chose. The server checks the shape and the widget key.
 * Framework-free.
 */
export interface TableSortContext { key: string; label: string; dir: 'asc' | 'desc' }
export interface TableFilterContext { key: string; label: string; kind: 'VALUES' | 'RANGE' | 'DATES'; values?: string[]; min?: number; max?: number; from?: string; to?: string }
export interface TableContext { widgetKey: string; sorts: TableSortContext[]; filters: TableFilterContext[]; shown: number; of: number }

/** The table's arrangement, or undefined when it has no widget key or is as it opens (nothing sorted or filtered, every row shown). */
export function tableContext(handle: TableHandle | null | undefined): TableContext | undefined {
  if (!handle?.widgetKey) return undefined
  const label = (key: string) => handle.columns.find((c) => c.key === key)?.label ?? key
  const sorts = handle.view.sorts.slice(0, MAX_SORTS).map((s) => ({ key: s.key, label: label(s.key), dir: s.dir }))
  const filters: TableFilterContext[] = []
  for (const c of handle.columns) {
    const f = handle.view.filters[c.key]
    if (!f || !isActive(f)) continue
    filters.push(f.kind === 'values' ? { key: c.key, label: c.label, kind: 'VALUES', values: f.values }
      : f.kind === 'range' ? { key: c.key, label: c.label, kind: 'RANGE', ...(f.min !== undefined ? { min: f.min } : {}), ...(f.max !== undefined ? { max: f.max } : {}) }
        : { key: c.key, label: c.label, kind: 'DATES', ...(f.from ? { from: f.from } : {}), ...(f.to ? { to: f.to } : {}) })
  }
  const passing = applyColumnFilters(handle.rows, handle.columns, handle.view.filters).length
  const shown = handle.view.rows ? Math.min(passing, handle.view.rows) : passing
  if (sorts.length === 0 && filters.length === 0 && shown === handle.rows.length) return undefined
  return { widgetKey: handle.widgetKey, sorts, filters, shown, of: handle.rows.length }
}

/**
 * The table Winston is told about: the one the chart handoff named, else the only one on the page that has a widget key, else none (never a guess between two).
 */
export function tableToTell(entries: readonly TableEntry[], chartWidgetKey?: string): TableEntry | null {
  const keyed = entries.filter((e) => e.widgetKey)
  const named = chartWidgetKey ? keyed.find((e) => e.widgetKey === chartWidgetKey) : undefined
  return named ?? (keyed.length === 1 ? keyed[0] : null)
}

const num = (n: number) => String(Math.round(n * 100) / 100)

/** The line shown under the question box, matching the sentence the server gives the model: 'Sorted by Balance descending; Status is "Late"; showing 4 of 12 rows'. */
export function describeTableContext(t: TableContext | undefined): string | null {
  if (!t) return null
  const parts: string[] = []
  if (t.sorts.length) parts.push('sorted by ' + t.sorts.map((s) => `${s.label} ${s.dir === 'asc' ? 'ascending' : 'descending'}`).join(', then '))
  for (const f of t.filters) {
    if (f.kind === 'VALUES') parts.push(`${f.label} is ${(f.values ?? []).map((v) => `"${v}"`).join(' or ')}`)
    else if (f.kind === 'RANGE') parts.push(`${f.label} ${f.min !== undefined && f.max !== undefined ? `from ${num(f.min)} to ${num(f.max)}` : f.min !== undefined ? `at least ${num(f.min)}` : `at most ${num(f.max ?? 0)}`}`)
    else parts.push(`${f.label} ${f.from && f.to ? `from ${f.from} to ${f.to}` : f.from ? `from ${f.from}` : `to ${f.to}`}`)
  }
  if (t.shown < t.of) parts.push(`showing ${t.shown} of ${t.of} rows`)
  return parts.length ? parts.join('; ') : null
}
