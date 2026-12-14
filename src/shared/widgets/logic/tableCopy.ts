/** The rows of a table as drawn, as tab-separated text for the clipboard (what is on screen, not an export). Pure. A missing value reads "Not available", never 0. */
import { tableToTsv } from './chartExport'
import { cellText, type ColumnInput, type Row } from './table'

export const tableCopyText = (cols: readonly ColumnInput[], rows: readonly Row[]): string =>
  tableToTsv(cols.map((c) => c.label), rows.map((r) => cols.map((c) => cellText(c, r))))

/** The columns the Sort by control offers: the ones a person can sort, in the order they are drawn. */
export const sortChoices = (cols: readonly ColumnInput[]): ColumnInput[] => cols.filter((c) => c.sortable)
