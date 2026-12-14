/**
 * The link between Winston and the tables on the page (table experience plan, P8). A table that Winston may arrange registers a getter for its present columns, rows and view and a way
 * to set the view; Winston's step reads and sets it, so a proposal changes only how the table is drawn. Pure module state; React reads it through useSyncExternalStore.
 * A sensitive or guide-only table never registers, so none of its values reaches Winston.
 */
import type { ColumnInput, Row } from './table'
import type { TableView } from './tableFilters'

export interface TableHandle {
  title: string
  /** The widget library's key for this table when it has one; Winston may be told how the table is arranged only then. */
  widgetKey?: string
  columns: readonly ColumnInput[]
  rows: readonly Row[]
  view: TableView
  /** Whether the person is signed in, so a named view can be kept. */
  canKeep: boolean
  setView: (next: TableView) => void
}

export interface TableEntry { id: string; title: string; widgetKey?: string }

const handles = new Map<string, () => TableHandle>()
const listeners = new Set<() => void>()
let snapshot: readonly TableEntry[] = []

const publish = () => {
  snapshot = [...handles].map(([id, get]) => { const h = get(); return { id, title: h.title, ...(h.widgetKey ? { widgetKey: h.widgetKey } : {}) } })
  listeners.forEach((l) => l())
}

/** Registers a table; the returned function takes it off again. */
export function registerTable(id: string, get: () => TableHandle): () => void {
  handles.set(id, get)
  publish()
  return () => {
    handles.delete(id)
    publish()
  }
}

/** Tells readers the arrangement of a registered table changed (a sort or a filter), so what is drawn from it is read afresh. */
export const touchTables = (): void => publish()

export const subscribeTables = (l: () => void): (() => void) => {
  listeners.add(l)
  return () => { listeners.delete(l) }
}
export const tableEntries = (): readonly TableEntry[] => snapshot
export const tableHandle = (id: string): TableHandle | null => handles.get(id)?.() ?? null

/** The table the words are about: the one whose title they name, else the only one, else the first. */
export function chooseTable(text: string, entries: readonly TableEntry[]): TableEntry | null {
  const said = text.toLowerCase()
  return entries.find((e) => said.includes(e.title.toLowerCase())) ?? entries[0] ?? null
}
