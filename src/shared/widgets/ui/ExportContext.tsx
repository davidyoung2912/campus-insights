import { createContext } from 'react'
import type { DashboardPage } from '../../api/endpoints'

/** Which dashboard page, filters and date a table is drawn under, so its Export button can ask the server for that table (the server re-checks permission and scope). Absent where a table has no export. */
export interface TableExportSource { page: DashboardPage; filters: Record<string, string>; asOf: string }
export const TableExportContext = createContext<TableExportSource | null>(null)
