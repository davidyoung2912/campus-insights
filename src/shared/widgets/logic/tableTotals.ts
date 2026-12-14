import { cellText, type ColumnInput, type Row } from './table'

/**
 * The server's totals row, as text for the columns on screen. The browser never adds anything: a column has a total only when the server marked it SUM and sent a value; a
 * marked column whose total is null (a row had no value) says so instead of showing zero. A column the server did not mark is left empty.
 */
export interface TotalCell { key: string; label: string; text: string | null }

export function totalCells(cols: readonly ColumnInput[], sumKeys: ReadonlySet<string>, totals: Row | undefined): TotalCell[] {
  if (!totals) return []
  return cols.map((c) => ({
    key: c.key,
    label: c.label,
    text: sumKeys.has(c.key) ? (totals[c.key] == null ? 'Not available' : cellText(c, totals)) : null,
  }))
}

/** Whether a totals row is worth drawing: at least one visible column has a total. */
export const hasTotals = (cells: readonly TotalCell[]) => cells.some((c) => c.text !== null)
