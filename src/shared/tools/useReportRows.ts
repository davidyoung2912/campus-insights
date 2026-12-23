import { useEffect, useId } from 'react'
import type { ColumnInput, Row } from '../widgets/logic/table'
import { pageRows, pageTicked, type RowStore, type RowTable } from './pageRows'

/** Compared by content, so the columns and rows may be built as the component renders. A null title reports nothing. */
function useReport(store: RowStore, title: string | null, columns: readonly ColumnInput[], rows: readonly Row[], total?: number): void {
  const id = useId()
  const table = title === null ? '' : JSON.stringify({ title, columns, rows, total: Math.max(total ?? 0, rows.length) } satisfies RowTable)
  useEffect(() => (table ? store.report(id, JSON.parse(table) as RowTable) : undefined), [store, id, table])
}

/** Tells the drawer which rows a list is showing. An empty list reports nothing. */
export function useReportRows(title: string | null, columns: readonly ColumnInput[], rows: readonly Row[], total?: number): void {
  useReport(pageRows, rows.length === 0 ? null : title, columns, rows, total)
}

/** Tells the drawer which rows are ticked in a list that can be ticked, none included. A null title is a list that cannot be. */
export function useReportTicked(title: string | null, columns: readonly ColumnInput[], rows: readonly Row[]): void {
  useReport(pageTicked, title, columns, rows)
}
