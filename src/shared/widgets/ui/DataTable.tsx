import { ManagedTable } from './ManagedTable'
import type { Row } from '../logic/table'
import type { DataTableData } from '../../api/types'

/**
 * A table drawn from a server widget: the adapter from `DataTableData` to the one table engine (`ManagedTable`). Everything a table can do lives there;
 * this only maps the server's columns, rows, declared totals and row count, so a fix or a feature lands once.
 */
export function DataTable({ table, headingLevel = 3, exportKey, tableId }: { table: DataTableData; headingLevel?: 2 | 3; exportKey?: string; tableId?: string }) {
  return (
    <ManagedTable
      title={table.title}
      headingLevel={headingLevel}
      columns={table.columns}
      rows={table.rows as Row[]}
      totals={table.totals as Row | undefined}
      additive={table.columns.filter((c) => c.aggregation === 'SUM').map((c) => c.key)}
      totalRows={table.totalRows ?? undefined}
      seeAllRoute={table.route ?? undefined}
      exportKey={exportKey}
      tableId={tableId}
    />
  )
}
