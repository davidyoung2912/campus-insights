/** Table layout: which columns show and in what order, and multi-column sorting. Pure; the stored form comes from untrusted device storage. */
import type { ColumnInput, Row, Sort } from './table'
import { cellText, sortRows } from './table'

export interface TableLayout { order: readonly string[]; hidden: readonly string[] }
export const DEFAULT_LAYOUT: TableLayout = { order: [], hidden: [] }

const strings = (v: unknown): string[] => (Array.isArray(v) ? v.filter((x): x is string => typeof x === 'string') : [])

/** A layout from stored data; anything malformed falls back to the default. */
export function parseLayout(raw: unknown): TableLayout {
  if (!raw || typeof raw !== 'object') return DEFAULT_LAYOUT
  const o = raw as Record<string, unknown>
  return { order: [...new Set(strings(o.order))], hidden: [...new Set(strings(o.hidden))] }
}

/** The full column order: the saved order for columns that still exist, then any new column in its original place at the end. */
export function fullOrder(cols: readonly ColumnInput[], layout: TableLayout): string[] {
  const keys = cols.map((c) => c.key)
  const known = layout.order.filter((k) => keys.includes(k))
  return [...known, ...keys.filter((k) => !known.includes(k))]
}

/** The columns to draw. At least one column always shows (hiding every one is ignored). */
export function applyLayout(cols: readonly ColumnInput[], layout: TableLayout): ColumnInput[] {
  const byKey = new Map(cols.map((c) => [c.key, c]))
  const ordered = fullOrder(cols, layout).map((k) => byKey.get(k)!)
  const shown = ordered.filter((c) => !layout.hidden.includes(c.key))
  return shown.length ? shown : ordered.slice(0, 1)
}

/** Moves a column by `delta` places in the full order (clamped); returns a new layout. */
export function moveColumn(cols: readonly ColumnInput[], layout: TableLayout, key: string, delta: number): TableLayout {
  const order = fullOrder(cols, layout)
  const from = order.indexOf(key)
  if (from < 0) return { ...layout, order }
  const to = Math.min(order.length - 1, Math.max(0, from + delta))
  order.splice(to, 0, order.splice(from, 1)[0])
  return { ...layout, order }
}

/** Moves a column to the position of another (for drag and drop). */
export function moveColumnTo(cols: readonly ColumnInput[], layout: TableLayout, key: string, targetKey: string): TableLayout {
  const order = fullOrder(cols, layout)
  const from = order.indexOf(key)
  const to = order.indexOf(targetKey)
  if (from < 0 || to < 0 || from === to) return { ...layout, order }
  order.splice(to, 0, order.splice(from, 1)[0])
  return { ...layout, order }
}

/** Shows or hides a column. The last visible column cannot be hidden. */
export function toggleColumn(cols: readonly ColumnInput[], layout: TableLayout, key: string): TableLayout {
  if (layout.hidden.includes(key)) return { ...layout, hidden: layout.hidden.filter((k) => k !== key) }
  const visible = cols.filter((c) => !layout.hidden.includes(c.key))
  if (visible.length <= 1) return layout
  return { ...layout, hidden: [...layout.hidden, key] }
}

export const isDefaultLayout = (l: TableLayout): boolean => l.order.length === 0 && l.hidden.length === 0

/** The storage key for one table, from its title. */
export const layoutKey = (title: string): string => `campus-insights:table:${title.toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '')}`

export const MAX_SORTS = 3

/** A header click. Plain: this column alone cycles none, ascending, descending. With `additive` (Shift): add the column as a further sort, or cycle it in place. */
export function nextSorts(current: readonly Sort[], key: string, additive: boolean): Sort[] {
  const at = current.findIndex((s) => s.key === key)
  const cycled = (s: Sort | undefined): Sort | null => (!s ? { key, dir: 'asc' } : s.dir === 'asc' ? { key, dir: 'desc' } : null)
  if (!additive) {
    const next = cycled(at === 0 && current.length === 1 ? current[0] : undefined)
    return next ? [next] : []
  }
  if (at < 0) return current.length >= MAX_SORTS ? [...current] : [...current, { key, dir: 'asc' }]
  const next = cycled(current[at])
  return next ? current.map((s, i) => (i === at ? next : s)) : current.filter((_, i) => i !== at)
}

/** Sorted by each sort in turn (the first is the main one); ties keep their original order. */
export function sortRowsMulti(rows: readonly Row[], cols: readonly ColumnInput[], sorts: readonly Sort[]): Row[] {
  let out = [...rows]
  for (const s of [...sorts].reverse()) out = sortRows(out, cols, s)
  return out
}

/** `aria-sort` for a header, and the sort's place when there is more than one. */
export function sortState(sorts: readonly Sort[], key: string): { aria: 'ascending' | 'descending' | 'none'; place: number | null } {
  const i = sorts.findIndex((s) => s.key === key)
  if (i < 0) return { aria: 'none', place: null }
  return { aria: sorts[i].dir === 'asc' ? 'ascending' : 'descending', place: sorts.length > 1 ? i + 1 : null }
}

/** Rows whose shown text contains every word of the query (case ignored). An empty query keeps every row. */
export function filterRows(rows: readonly Row[], cols: readonly ColumnInput[], query: string): Row[] {
  const words = query.toLowerCase().split(/\s+/).filter(Boolean)
  if (!words.length) return [...rows]
  return rows.filter((r) => {
    const text = cols.map((c) => cellText(c, r)).join(' ').toLowerCase()
    return words.every((w) => text.includes(w))
  })
}
