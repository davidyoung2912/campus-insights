import type { ColumnInput, Row } from '../widgets/logic/table'

/**
 * The lists a page is showing, as the person has them: filtered and in their order. Whatever draws a list reports it, so a tool works on exactly what is on screen (the tools that follow
 * the selection, docs/tool-expansion-plan.md TE1). Tables of people, access or operations data are never reported. Memory only; framework-free.
 */
export interface RowTable {
  title: string
  columns: readonly ColumnInput[]
  rows: readonly Row[]
  /** Rows the server holds, which may be more than were sent. */
  total: number
}

export interface RowStore {
  get(): readonly RowTable[]
  /** `id` is the drawing component's own, so a redraw replaces its list and two lists with one title are both kept. */
  report(id: string, table: RowTable): () => void
  subscribe(listener: () => void): () => void
}

function rowStore(): RowStore {
  const reports = new Map<string, RowTable>()
  const listeners = new Set<() => void>()
  let snapshot: readonly RowTable[] = []
  const publish = (): void => {
    snapshot = [...reports.values()]
    listeners.forEach((l) => l())
  }
  return {
    get: () => snapshot,
    report(id, table) {
      reports.set(id, table)
      publish()
      return () => {
        if (reports.get(id) !== table) return
        reports.delete(id)
        publish()
      }
    },
    subscribe(listener) {
      listeners.add(listener)
      return () => void listeners.delete(listener)
    },
  }
}

export const pageRows = rowStore()

/** The rows ticked for a bulk action. A list that can be ticked reports here even while nothing is, so a tool knows the page has ticking. */
export const pageTicked = rowStore()
