import { useEffect, useId } from 'react'
import type { ColumnInput, Row } from '../widgets/logic/table'
import { pageRows, type RowTable } from './pageRows'

/**
 * Tells the drawer which rows a list is showing. Compared by content, so the columns and rows may be built as the component renders. An empty list, or a null title, reports nothing.
 */
export function useReportRows(title: string | null, columns: readonly ColumnInput[], rows: readonly Row[], total?: number): void {
  const id = useId()
  const table = title === null || rows.length === 0 ? '' : JSON.stringify({ title, columns, rows, total: Math.max(total ?? 0, rows.length) } satisfies RowTable)
  useEffect(() => (table ? pageRows.report(id, JSON.parse(table) as RowTable) : undefined), [id, table])
}
